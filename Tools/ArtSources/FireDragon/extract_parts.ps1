$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class FireDragonV8Extractor
{
    public static string ExtractRegion(
        string sourcePath,
        int x0, int y0, int w, int h,
        bool flipX,
        int pad,
        string outputPath)
    {
        using (var src = new Bitmap(sourcePath))
        {
            x0 = Math.Max(0, Math.Min(src.Width - 1, x0));
            y0 = Math.Max(0, Math.Min(src.Height - 1, y0));
            w = Math.Max(1, Math.Min(src.Width - x0, w));
            h = Math.Max(1, Math.Min(src.Height - y0, h));

            using (var cell = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(cell))
                {
                    g.DrawImage(src, new Rectangle(0, 0, w, h), new Rectangle(x0, y0, w, h), GraphicsUnit.Pixel);
                }

                var rect = new Rectangle(0, 0, w, h);
                var data = cell.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                int stride = data.Stride;
                byte[] buf = new byte[stride * h];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);

                for (int y = 0; y < h; y++)
                {
                    int rowOffset = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        int idx = rowOffset + x * 4;
                        byte b = buf[idx + 0];
                        byte g2 = buf[idx + 1];
                        byte r = buf[idx + 2];

                        float rf = r / 255f, gf = g2 / 255f, bf = b / 255f;
                        float maxRB = Math.Max(rf, bf);
                        float greenExcess = gf - maxRB;

                        if (gf > 0.40f && greenExcess > 0.10f && rf < 0.72f)
                        {
                            float alpha = 1.0f - (greenExcess - 0.10f) / 0.18f;
                            if (alpha <= 0.02f)
                            {
                                buf[idx + 0] = buf[idx + 1] = buf[idx + 2] = buf[idx + 3] = 0;
                            }
                            else
                            {
                                alpha = Math.Max(0f, Math.Min(1f, alpha));
                                buf[idx + 3] = (byte)Math.Round(alpha * 255f);
                                buf[idx + 1] = (byte)Math.Round(Math.Min((float)g2, Math.Max((float)r, (float)b) * 0.92f));
                            }
                        }
                        else if (greenExcess > 0.025f && rf < 0.65f)
                        {
                            buf[idx + 1] = (byte)Math.Round(Math.Min((float)g2, Math.Max((float)r, (float)b)));
                        }
                    }
                }

                // Keep largest connected component
                int[,] labels = new int[w, h];
                int currentLabel = 0, bestLabel = 0, bestCount = 0;
                int[] qx = new int[w * h];
                int[] qy = new int[w * h];

                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        if (labels[x, y] != 0) continue;
                        if (buf[y * stride + x * 4 + 3] <= 24) continue;

                        currentLabel++;
                        int head = 0, tail = 0;
                        qx[tail] = x; qy[tail] = y; tail++;
                        labels[x, y] = currentLabel;

                        while (head < tail)
                        {
                            int cx = qx[head], cy = qy[head]; head++;
                            for (int dy = -1; dy <= 1; dy++)
                            {
                                int ny = cy + dy;
                                if (ny < 0 || ny >= h) continue;
                                for (int dx = -1; dx <= 1; dx++)
                                {
                                    int nx = cx + dx;
                                    if (nx < 0 || nx >= w || labels[nx, ny] != 0) continue;
                                    if (buf[ny * stride + nx * 4 + 3] > 24)
                                    {
                                        labels[nx, ny] = currentLabel;
                                        qx[tail] = nx; qy[tail] = ny; tail++;
                                    }
                                }
                            }
                        }
                        if (tail > bestCount) { bestCount = tail; bestLabel = currentLabel; }
                    }
                }

                int minX = w, minY = h, maxX = -1, maxY = -1;
                for (int y = 0; y < h; y++)
                {
                    int rowOffset = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        int idx = rowOffset + x * 4;
                        if (labels[x, y] != bestLabel)
                        {
                            bool nearMain = false;
                            if (buf[idx + 3] > 0)
                            {
                                for (int dy = -1; dy <= 1 && !nearMain; dy++)
                                    for (int dx = -1; dx <= 1 && !nearMain; dx++)
                                    {
                                        int nx = x + dx, ny = y + dy;
                                        if (nx >= 0 && nx < w && ny >= 0 && ny < h && labels[nx, ny] == bestLabel)
                                            nearMain = true;
                                    }
                            }
                            if (!nearMain)
                            {
                                buf[idx + 0] = buf[idx + 1] = buf[idx + 2] = buf[idx + 3] = 0;
                                continue;
                            }
                        }
                        if (buf[idx + 3] > 8)
                        {
                            if (x < minX) minX = x; if (x > maxX) maxX = x;
                            if (y < minY) minY = y; if (y > maxY) maxY = y;
                        }
                    }
                }

                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
                cell.UnlockBits(data);

                int cropW = maxX - minX + 1;
                int cropH = maxY - minY + 1;
                int outW = cropW + pad * 2;
                int outH = cropH + pad * 2;

                using (var cropped = new Bitmap(outW, outH, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(cropped))
                    {
                        g.Clear(Color.Transparent);
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.DrawImage(cell, new Rectangle(pad, pad, cropW, cropH), new Rectangle(minX, minY, cropW, cropH), GraphicsUnit.Pixel);
                    }
                    if (flipX)
                        cropped.RotateFlip(RotateFlipType.RotateNoneFlipX);

                    Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
                    cropped.Save(outputPath, ImageFormat.Png);
                    return string.Format("{0}: {1}x{2}", Path.GetFileName(outputPath), outW, outH);
                }
            }
        }
    }

    public static string ExtractCell(string sourcePath, int rows, int cols, int row, int col, bool flipX, int pad, string outputPath)
    {
        using (var src = new Bitmap(sourcePath))
        {
            int cw = src.Width / cols;
            int ch = src.Height / rows;
            int x0 = col * cw + (col > 0 ? 2 : 0);
            int y0 = row * ch + (row > 0 ? 2 : 0);
            int w = ((col == cols - 1) ? (src.Width - col * cw) : cw) - (col > 0 ? 2 : 0) - (col < cols - 1 ? 2 : 0);
            int h = ((row == rows - 1) ? (src.Height - row * ch) : ch) - (row > 0 ? 2 : 0) - (row < rows - 1 ? 2 : 0);
            return ExtractRegion(sourcePath, x0, y0, w, h, flipX, pad, outputPath);
        }
    }

    public static void SaveTightlyCropped(Bitmap src, string outPath, int pad)
    {
        int w = src.Width, h = src.Height;
        int minX = w, minY = h, maxX = 0, maxY = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (src.GetPixel(x, y).A > 12)
                {
                    if (x < minX) minX = x; if (x > maxX) maxX = x;
                    if (y < minY) minY = y; if (y > maxY) maxY = y;
                }
        if (maxX < minX) { src.Save(outPath, ImageFormat.Png); return; }
        int cw = maxX - minX + 1, ch = maxY - minY + 1;
        using (var cropped = new Bitmap(cw + pad * 2, ch + pad * 2, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(cropped))
        {
            g.Clear(Color.Transparent);
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(src, new Rectangle(pad, pad, cw, ch), new Rectangle(minX, minY, cw, ch), GraphicsUnit.Pixel);
            cropped.Save(outPath, ImageFormat.Png);
        }
    }

    // v8: Preserve 100% FULL natural torso volume (ZERO horizontal width squish!).
    // Only blends the top neck cut oval into solid shaded crimson so it hides cleanly behind the head.
    public static void RefineTorsoNeckCapOnly(string pngPath, float ovalCx, float ovalCy, float ovalRx, float ovalRy, int baseR, int baseG, int baseB)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var bmp = new Bitmap(ms))
        {
            int w = bmp.Width, h = bmp.Height;
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                if (ny > ovalCy + ovalRy + 0.05f) continue;
                for (int x = 0; x < w; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (c.A == 0) continue;
                    float nx = (float)x / w;
                    float odx = (nx - ovalCx) / ovalRx;
                    float ody = (ny - ovalCy) / ovalRy;
                    float od2 = odx * odx + ody * ody;
                    if (od2 < 1.0f)
                    {
                        float wCap = 1f - od2;
                        wCap = wCap * wCap * (3f - 2f * wCap);
                        float shade = 0.78f + ny * 0.85f;
                        int tr = Math.Min(232, (int)(baseR * shade));
                        int tg = Math.Min(48, (int)(baseG * shade));
                        int tb = Math.Min(32, (int)(baseB * shade));
                        int r = (int)Math.Round(c.R * (1f - wCap * 0.88f) + tr * (wCap * 0.88f));
                        int g2 = (int)Math.Round(c.G * (1f - wCap * 0.88f) + tg * (wCap * 0.88f));
                        int b = (int)Math.Round(c.B * (1f - wCap * 0.88f) + tb * (wCap * 0.88f));
                        c = Color.FromArgb(c.A, r, g2, b);
                    }
                    if (ny < 0.055f)
                    {
                        float t = Math.Max(0f, ny / 0.055f);
                        float s = t * t * (3f - 2f * t);
                        c = Color.FromArgb((int)(c.A * s), c.R, c.G, c.B);
                    }
                    bmp.SetPixel(x, y, c);
                }
            }
            SaveTightlyCropped(bmp, pngPath, 8);
        }
    }

    public static void RotateBitmapInPlace(string pngPath, float angleDeg)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var src = new Bitmap(ms))
        {
            int pad = 48;
            int w = src.Width + pad * 2, h = src.Height + pad * 2;
            using (var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(dst))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.TranslateTransform(w * 0.50f, h * 0.50f);
                g.RotateTransform(angleDeg);
                g.TranslateTransform(-w * 0.50f, -h * 0.50f);
                g.DrawImage(src, pad, pad, src.Width, src.Height);
                SaveTightlyCropped(dst, pngPath, 8);
            }
        }
    }

    public static void TrimBelowRow(string pngPath, int maxKeepRow, int padBottom)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var src = new Bitmap(ms))
        {
            int keepH = Math.Min(src.Height, maxKeepRow);
            int outH = keepH + padBottom;
            using (var dst = new Bitmap(src.Width, outH, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(dst))
                {
                    g.Clear(Color.Transparent);
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.DrawImage(src, new Rectangle(0, 0, src.Width, keepH), new Rectangle(0, 0, src.Width, keepH), GraphicsUnit.Pixel);
                }
                SaveTightlyCropped(dst, pngPath, 8);
            }
        }
    }

    // Carves Baby_Head (HeadUpper) directly from unrotated Baby_HeadClosed cleanly along the smile line
    // so zero closed-smile ghost remains when Baby opens its mouth to eat!
    public static void CarveBabyHeadUpperClean(string headClosedPath, string headUpperOutPath)
    {
        using (var closed = new Bitmap(headClosedPath))
        {
            int w = closed.Width, h = closed.Height;
            using (var upper = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < h; y++)
                {
                    float ny = (float)y / h;
                    for (int x = 0; x < w; x++)
                    {
                        float nx = (float)x / w;
                        Color c = closed.GetPixel(x, y);
                        if (c.A == 0) continue;

                        // Smooth upper lip contour for unrotated Baby_HeadClosed:
                        // Removes ONLY the mouth opening (nx=0.0..0.46) and keeps the ENTIRE right cheek 100% unbroken!
                        float cutY = 1.05f;
                        if (nx < 0.25f)
                        {
                            float t = nx / 0.25f;
                            float s = t * t * (3f - 2f * t);
                            cutY = 0.77f + s * 0.055f;
                        }
                        else if (nx < 0.46f)
                        {
                            float t = (nx - 0.25f) / 0.21f;
                            float s = t * t * (3f - 2f * t);
                            cutY = 0.825f - s * 0.085f;
                        }
                        else if (nx < 0.56f)
                        {
                            float t = (nx - 0.46f) / 0.10f;
                            float s = t * t * (3f - 2f * t);
                            cutY = 0.740f + s * 0.310f;
                        }

                        if (ny > cutY)
                        {
                            float over = (ny - cutY) * h;
                            if (nx < 0.46f && over <= 2.2f)
                            {
                                float k = 1f - over / 2.2f;
                                upper.SetPixel(x, y, Color.FromArgb((int)(c.A * k), 58, 14, 10));
                            }
                            continue;
                        }
                        upper.SetPixel(x, y, c);
                    }
                }
                upper.Save(headUpperOutPath, ImageFormat.Png);
            }
        }
    }

    // Adds two crisp fierce lower fangs onto Adult_JawLower so CombatAttack roar matches Web Demo attack-4/5!
    public static void EnhanceAdultJawWithFangs(string jawPath)
    {
        byte[] bytes = File.ReadAllBytes(jawPath);
        using (var ms = new MemoryStream(bytes))
        using (var bmp = new Bitmap(ms))
        {
            int w = bmp.Width, h = bmp.Height;
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Action<float, float, float, float> drawFang = (fx, fy, fw, fh) =>
                {
                    var pts = new[]
                    {
                        new PointF(fx - fw * 0.5f, fy + fh),
                        new PointF(fx - fw * 0.12f, fy),
                        new PointF(fx + fw * 0.5f, fy + fh)
                    };
                    using (var path = new GraphicsPath())
                    {
                        path.AddPolygon(pts);
                        using (var br = new LinearGradientBrush(new PointF(fx, fy), new PointF(fx, fy + fh),
                            Color.FromArgb(255, 255, 250, 238), Color.FromArgb(255, 232, 206, 178)))
                            g.FillPath(br, path);
                        using (var pen = new Pen(Color.FromArgb(255, 58, 16, 10), 3.0f))
                        {
                            pen.LineJoin = LineJoin.Round;
                            g.DrawPath(pen, path);
                        }
                    }
                };
                // Front & side lower fangs sitting cleanly on lower rim
                drawFang(w * 0.14f, h * 0.50f, w * 0.068f, h * 0.17f);
                drawFang(w * 0.27f, h * 0.54f, w * 0.062f, h * 0.15f);
            }
            bmp.Save(jawPath, ImageFormat.Png);
        }
    }

    public static void WarmFarLimb(string pngPath)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var bmp = new Bitmap(ms))
        {
            int w = bmp.Width, h = bmp.Height;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (c.A == 0) continue;
                    float luma = (0.299f * c.R + 0.587f * c.G + 0.114f * c.B) / 255f;
                    bool isClaw = c.R > 165 && c.G > 135 && c.B > 105;
                    if (luma > 0.18f && !isClaw)
                    {
                        int r = Math.Min(232, (int)Math.Round(c.R * 1.22f + 14));
                        int g2 = Math.Min(108, (int)Math.Round(c.G * 1.15f + 6));
                        int b = Math.Min(72, (int)Math.Round(c.B * 1.04f));
                        bmp.SetPixel(x, y, Color.FromArgb(c.A, r, g2, b));
                    }
                }
            }
            bmp.Save(pngPath, ImageFormat.Png);
        }
    }

    public static void PrepareSeamlessNearLimb(
        string pngPath,
        float cropTopFrac,
        float seamTopFrac,
        byte torsoR, byte torsoG, byte torsoB)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var raw = new Bitmap(ms))
        {
            int rw = raw.Width, rh = raw.Height;
            int minY = rh, maxY = 0;
            for (int y = 0; y < rh; y++)
                for (int x = 0; x < rw; x++)
                    if (raw.GetPixel(x, y).A > 20)
                    {
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }

            int bh = Math.Max(1, maxY - minY);
            int cropStartY = minY + (int)Math.Round(bh * cropTopFrac);
            int keepH = Math.Max(16, rh - cropStartY);
            int dstW = rw;
            int dstH = keepH + 8;

            using (var bmp = new Bitmap(dstW, dstH, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.DrawImage(raw, new Rectangle(0, 8, dstW, keepH), new Rectangle(0, cropStartY, rw, keepH), GraphicsUnit.Pixel);
                }

                int w = bmp.Width, h = bmp.Height;
                var rect = new Rectangle(0, 0, w, h);
                var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                int stride = data.Stride;
                byte[] buf = new byte[stride * h];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);

                int bMinY = h, bMaxY = 0;
                for (int y = 0; y < h; y++)
                {
                    int ro = y * stride;
                    for (int x = 0; x < w; x++)
                        if (buf[ro + x * 4 + 3] > 20)
                        {
                            if (y < bMinY) bMinY = y;
                            if (y > bMaxY) bMaxY = y;
                        }
                }
                float nbh = Math.Max(1f, bMaxY - bMinY);

                for (int y = bMinY; y <= bMaxY; y++)
                {
                    float ny = (y - bMinY) / nbh;
                    if (ny > seamTopFrac + 0.16f) continue;
                    int ro = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        int idx = ro + x * 4;
                        byte a = buf[idx + 3];
                        if (a == 0) continue;

                        byte b = buf[idx + 0], g2 = buf[idx + 1], r = buf[idx + 2];
                        float luma = (0.299f * r + 0.587f * g2 + 0.114f * b) / 255f;

                        // Replace any top-cap pale highlight glare with rich shaded torso crimson
                        bool isPaleBallGlare = ny < seamTopFrac + 0.12f && (b > 55 && g2 > 64 && r > 165) && !(r > 210 && g2 > 140 && b < 75);
                        if (isPaleBallGlare)
                        {
                            float k = Math.Max(0f, Math.Min(1f, 1f - ny / (seamTopFrac + 0.12f)));
                            buf[idx + 2] = (byte)Math.Round(r * (1f - k * 0.85f) + torsoR * (k * 0.85f));
                            buf[idx + 1] = (byte)Math.Round(g2 * (1f - k * 0.85f) + torsoG * (k * 0.85f));
                            buf[idx + 0] = (byte)Math.Round(b * (1f - k * 0.85f) + torsoB * (k * 0.85f));
                        }

                        // Soften ONLY dark black top-cap outline pixels so no dark sticker edge sits across torso
                        if (ny < seamTopFrac && luma < 0.24f)
                        {
                            float k = 1f - ny / Math.Max(0.01f, seamTopFrac);
                            float blend = Math.Min(1f, k * 1.25f);
                            buf[idx + 2] = (byte)Math.Round(buf[idx + 2] * (1f - blend) + (torsoR * 0.82f) * blend);
                            buf[idx + 1] = (byte)Math.Round(buf[idx + 1] * (1f - blend) + (torsoG * 0.82f) * blend);
                            buf[idx + 0] = (byte)Math.Round(buf[idx + 0] * (1f - blend) + (torsoB * 0.82f) * blend);
                        }

                        // Arched/organic alpha feather across top seam (ZERO straight horizontal line!)
                        float nx = (float)x / w;
                        float arch = 1f - 0.35f * (float)Math.Pow((nx - 0.5f) * 2f, 2.0);
                        float fadeBand = (seamTopFrac * 0.92f) * arch;
                        if (ny < fadeBand)
                        {
                            float t = Math.Max(0f, Math.Min(1f, ny / Math.Max(0.01f, fadeBand)));
                            float smooth = t * t * (3f - 2f * t);
                            buf[idx + 3] = (byte)Math.Round(a * smooth * smooth);
                        }
                    }
                }

                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
                bmp.UnlockBits(data);
                bmp.Save(pngPath, ImageFormat.Png);
            }
        }
    }

    public static void PrepareSeamlessTailRoot(string pngPath, byte torsoR, byte torsoG, byte torsoB)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var bmp = new Bitmap(ms))
        {
            int w = bmp.Width, h = bmp.Height;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    if (nx > 0.22f) continue;
                    Color c = bmp.GetPixel(x, y);
                    if (c.A == 0) continue;

                    float t = nx / 0.22f;
                    float s = t * t * (3f - 2f * t);
                    int r = (int)Math.Round(c.R * s + torsoR * (1f - s));
                    int g2 = (int)Math.Round(c.G * s + torsoG * (1f - s));
                    int b = (int)Math.Round(c.B * s + torsoB * (1f - s));
                    int a = nx < 0.11f ? (int)Math.Round(c.A * (nx / 0.11f)) : c.A;
                    bmp.SetPixel(x, y, Color.FromArgb(a, r, g2, b));
                }
            }
            bmp.Save(pngPath, ImageFormat.Png);
        }
    }

    public static void PrepareSeamlessWingRoot(string pngPath, byte torsoR, byte torsoG, byte torsoB)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var bmp = new Bitmap(ms))
        {
            int w = bmp.Width, h = bmp.Height;
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    Color c = bmp.GetPixel(x, y);
                    if (c.A == 0) continue;

                    // Completely dissolve the bottom-left circular shoulder bulb & glare into clean torso crimson
                    float dx = (nx - 0.095f) / 0.175f;
                    float dy = (ny - 0.895f) / 0.185f;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d < 1.0f)
                    {
                        float k = 1f - d;
                        float s = k * k * (3f - 2f * k);
                        // Remove pale pink bulb glare completely
                        int r = (int)Math.Round(c.R * (1f - s * 0.96f) + (torsoR * 0.90f) * (s * 0.96f));
                        int g2 = (int)Math.Round(c.G * (1f - s * 0.96f) + (torsoG * 0.90f) * (s * 0.96f));
                        int b = (int)Math.Round(c.B * (1f - s * 0.96f) + (torsoB * 0.90f) * (s * 0.96f));
                        float aMul = d < 0.78f ? Math.Max(0f, (d - 0.25f) / 0.53f) : 1f;
                        aMul = aMul * aMul * (3f - 2f * aMul);
                        int a = (int)Math.Round(c.A * aMul);
                        bmp.SetPixel(x, y, Color.FromArgb(a, r, g2, b));
                    }
                }
            }
            bmp.Save(pngPath, ImageFormat.Png);
        }
    }

    public static void GenerateMouthBack(string outPath, bool warmFieryThroat)
    {
        const int w = 192, h = 160;
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(12, 12, w - 24, h - 24);
                using (var brush = new LinearGradientBrush(new PointF(0, 12), new PointF(w, h - 12),
                    Color.FromArgb(255, 86, 12, 16), Color.FromArgb(255, 52, 8, 12)))
                    g.FillPath(brush, path);
                if (warmFieryThroat)
                {
                    using (var glowPath = new GraphicsPath())
                    {
                        glowPath.AddEllipse(w * 0.42f, h * 0.20f, w * 0.46f, h * 0.56f);
                        using (var pgb = new PathGradientBrush(glowPath))
                        {
                            pgb.CenterColor = Color.FromArgb(195, 255, 138, 32);
                            pgb.SurroundColors = new[] { Color.FromArgb(0, 86, 12, 16) };
                            g.FillPath(pgb, glowPath);
                        }
                    }
                }
            }
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            bmp.Save(outPath, ImageFormat.Png);
        }
    }

    public static void GenerateEyelidsAndHungry(
        string headPath,
        float eyeCx, float eyeCy, float eyeRx, float eyeRy,
        float eyeAngleDeg,
        bool isAdult,
        Color lidTopColor, Color lidBotColor, Color lashColor,
        string halfOutPath, string closedOutPath, string hungryOutPath)
    {
        using (var head = new Bitmap(headPath))
        {
            int w = head.Width, h = head.Height;
            float cx = eyeCx * w, cy = eyeCy * h;
            float rx = eyeRx * w, ry = eyeRy * h;

            // 1. Closed Eyelid
            using (var closed = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(closed))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(cx, cy);
                g.RotateTransform(eyeAngleDeg);

                var eyeRect = new RectangleF(-rx * 1.12f, -ry * 1.14f, rx * 2.24f, ry * 2.28f);
                using (var brush = new LinearGradientBrush(new PointF(0, -ry * 1.1f), new PointF(0, ry * 1.1f), lidTopColor, lidBotColor))
                    g.FillEllipse(brush, eyeRect);
                using (var hiBrush = new SolidBrush(Color.FromArgb(65, 255, 195, 110)))
                    g.FillEllipse(hiBrush, -rx * 0.55f, -ry * 0.72f, rx * 1.10f, ry * 0.45f);
                using (var lashPen = new Pen(lashColor, Math.Max(3.5f, rx * 0.14f)))
                {
                    lashPen.StartCap = LineCap.Round; lashPen.EndCap = LineCap.Round;
                    g.DrawCurve(lashPen, new[]
                    {
                        new PointF(-rx * 0.92f, ry * 0.08f),
                        new PointF(-rx * 0.30f, ry * 0.36f),
                        new PointF( rx * 0.35f, ry * 0.32f),
                        new PointF( rx * 0.94f, -ry * 0.04f)
                    }, 0.5f);
                }
                closed.Save(closedOutPath, ImageFormat.Png);
            }

            // 2. Half Eyelid
            using (var half = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(half))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(cx, cy);
                g.RotateTransform(eyeAngleDeg);

                var eyeRect = new RectangleF(-rx * 1.10f, -ry * 1.14f, rx * 2.20f, ry * 2.28f);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(eyeRect);
                    g.SetClip(path);
                    using (var brush = new LinearGradientBrush(new PointF(0, -ry * 1.14f), new PointF(0, ry * 0.15f), lidTopColor, lidBotColor))
                        g.FillRectangle(brush, -rx * 1.2f, -ry * 1.2f, rx * 2.4f, ry * 1.32f);
                    g.ResetClip();
                }
                using (var lashPen = new Pen(lashColor, Math.Max(3.2f, rx * 0.12f)))
                {
                    lashPen.StartCap = LineCap.Round; lashPen.EndCap = LineCap.Round;
                    g.DrawCurve(lashPen, new[]
                    {
                        new PointF(-rx * 0.95f, ry * 0.05f),
                        new PointF(0f, ry * 0.18f),
                        new PointF( rx * 0.95f, -ry * 0.02f)
                    }, 0.45f);
                }
                half.Save(halfOutPath, ImageFormat.Png);
            }

            // 3. Hungry / Pleading Expression Overlay (matching Web Demo hungry-2/3.webp & Baby design sheet!)
            using (var hungry = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(hungry))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(cx, cy);
                g.RotateTransform(eyeAngleDeg);

                var eyeRect = new RectangleF(-rx * 1.05f, -ry * 1.08f, rx * 2.10f, ry * 2.16f);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(eyeRect);
                    g.SetClip(path);

                    if (isAdult)
                    {
                        // Expressive pleading amber-gold iris + white tear gleam (like Web Demo hungry-2/3!)
                        using (var irisBrush = new SolidBrush(Color.FromArgb(220, 212, 132, 22)))
                            g.FillEllipse(irisBrush, -rx * 0.62f, -ry * 0.35f, rx * 1.08f, ry * 1.18f);
                        using (var pupilBrush = new SolidBrush(Color.FromArgb(245, 72, 24, 8)))
                            g.FillEllipse(pupilBrush, -rx * 0.42f, -ry * 0.12f, rx * 0.66f, ry * 0.74f);
                        using (var shine = new SolidBrush(Color.FromArgb(245, 255, 255, 245)))
                        {
                            g.FillEllipse(shine, -rx * 0.45f, -ry * 0.25f, rx * 0.32f, ry * 0.32f);
                            g.FillEllipse(shine,  rx * 0.02f,  ry * 0.35f, rx * 0.18f, ry * 0.18f);
                        }
                    }
                    else
                    {
                        // Extra watery pleading sparkle at bottom of Baby's huge dark eye
                        using (var tear = new SolidBrush(Color.FromArgb(225, 255, 255, 255)))
                        {
                            g.FillEllipse(tear, -rx * 0.50f,  ry * 0.25f, rx * 0.30f, ry * 0.26f);
                            g.FillEllipse(tear,  rx * 0.18f,  ry * 0.38f, rx * 0.20f, ry * 0.18f);
                        }
                    }

                    // Drooping worried upper eyelid slanted up toward center/snout (classic sad puppy brow!)
                    var lidPoly = new[]
                    {
                        new PointF(-rx * 1.3f, -ry * 1.3f),
                        new PointF( rx * 1.3f, -ry * 1.3f),
                        new PointF( rx * 1.3f, -ry * 0.12f),
                        new PointF(-rx * 1.3f, -ry * 0.72f)
                    };
                    using (var lidBrush = new LinearGradientBrush(new PointF(0, -ry * 1.2f), new PointF(0, -ry * 0.1f), lidTopColor, lidBotColor))
                        g.FillPolygon(lidBrush, lidPoly);
                    g.ResetClip();
                }

                // Crisp worried/pleading eyebrow curve
                using (var browPen = new Pen(lashColor, Math.Max(4.0f, rx * 0.15f)))
                {
                    browPen.StartCap = LineCap.Round; browPen.EndCap = LineCap.Round;
                    g.DrawCurve(browPen, new[]
                    {
                        new PointF(-rx * 0.92f, -ry * 0.74f),
                        new PointF( 0f,         -ry * 0.52f),
                        new PointF( rx * 0.96f, -ry * 0.14f)
                    }, 0.45f);
                }
                hungry.Save(hungryOutPath, ImageFormat.Png);
            }
        }
    }
}
"@

Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing

$repo = "d:\DragonIslandReborn\DragonIslandReborn"
$gen = Join-Path $repo "Tools\ArtSources\FireDragon\Generated"
$adultOut = Join-Path $repo "Assets\Art\Dragons\Fire\Textures\Adult"
$babyOut = Join-Path $repo "Assets\Art\Dragons\Fire\Textures\Baby"

$adultSplit  = Join-Path $gen "adult_split_head_torso.jpg"
$adultCore   = Join-Path $gen "adult_parts_core.jpg"
$adultLimbs  = Join-Path $gen "adult_parts_limbs.jpg"
$adultWings8 = Join-Path $gen "adult_wings_v8.jpg"
$babyCore    = Join-Path $gen "baby_parts_core.jpg"
$babySplit   = Join-Path $gen "baby_split_core.jpg"
$babyLimbsV2 = Join-Path $gen "baby_chubby_limbs.jpg"
$babyLegs8   = Join-Path $gen "baby_forelegs_v8.jpg"

Write-Output "=== Extracting v8 Visual Recovery Adult Fire Dragon Parts ==="
Write-Output ([FireDragonV8Extractor]::ExtractCell($adultCore, 2, 2, 0, 1, $false, 8, (Join-Path $adultOut "Adult_HeadClosed.png")))
Write-Output ([FireDragonV8Extractor]::ExtractRegion($adultSplit,   0,   0, 585, 515, $false, 8, (Join-Path $adultOut "Adult_HeadUpper.png")))
Write-Output ([FireDragonV8Extractor]::ExtractRegion($adultSplit,   0, 515, 455, 505, $false, 8, (Join-Path $adultOut "Adult_JawLower.png")))
[FireDragonV8Extractor]::EnhanceAdultJawWithFangs((Join-Path $adultOut "Adult_JawLower.png"))

Write-Output ([FireDragonV8Extractor]::ExtractRegion($adultSplit, 465, 200, 555, 620, $false, 8, (Join-Path $adultOut "Adult_Torso.png")))
[FireDragonV8Extractor]::RefineTorsoNeckCapOnly((Join-Path $adultOut "Adult_Torso.png"), 0.26, 0.10, 0.19, 0.11, 206, 26, 18)

Write-Output ([FireDragonV8Extractor]::ExtractCell($adultCore, 2, 2, 1, 1, $false, 8, (Join-Path $adultOut "Adult_Tail.png")))
[FireDragonV8Extractor]::RotateBitmapInPlace((Join-Path $adultOut "Adult_Tail.png"), -8.0)

# v8 Heroic Broad Wings matching Approved Adult.png 1:1!
Write-Output ([FireDragonV8Extractor]::ExtractCell($adultWings8, 1, 2, 0, 0, $false, 8, (Join-Path $adultOut "Adult_WingNear.png")))
Write-Output ([FireDragonV8Extractor]::ExtractCell($adultWings8, 1, 2, 0, 1, $false, 8, (Join-Path $adultOut "Adult_WingFar.png")))

Write-Output ([FireDragonV8Extractor]::ExtractCell($adultLimbs, 2, 3, 0, 2, $false, 8, (Join-Path $adultOut "Adult_ForeLegNear.png")))
Write-Output ([FireDragonV8Extractor]::ExtractCell($adultLimbs, 2, 3, 1, 0, $false, 8, (Join-Path $adultOut "Adult_ForeLegFar.png")))
Write-Output ([FireDragonV8Extractor]::ExtractCell($adultLimbs, 2, 3, 1, 1, $false, 8, (Join-Path $adultOut "Adult_HindLegNear.png")))
Write-Output ([FireDragonV8Extractor]::ExtractCell($adultLimbs, 2, 3, 1, 2, $false, 8, (Join-Path $adultOut "Adult_HindLegFar.png")))

[FireDragonV8Extractor]::PrepareSeamlessNearLimb((Join-Path $adultOut "Adult_ForeLegNear.png"), 0.08, 0.24, 212, 24, 18)
[FireDragonV8Extractor]::PrepareSeamlessNearLimb((Join-Path $adultOut "Adult_HindLegNear.png"), 0.00, 0.22, 212, 24, 18)
[FireDragonV8Extractor]::WarmFarLimb((Join-Path $adultOut "Adult_ForeLegFar.png"))
[FireDragonV8Extractor]::WarmFarLimb((Join-Path $adultOut "Adult_HindLegFar.png"))
[FireDragonV8Extractor]::PrepareSeamlessWingRoot((Join-Path $adultOut "Adult_WingNear.png"), 218, 28, 22)
[FireDragonV8Extractor]::PrepareSeamlessTailRoot((Join-Path $adultOut "Adult_Tail.png"), 218, 28, 22)
[FireDragonV8Extractor]::GenerateMouthBack((Join-Path $adultOut "Adult_MouthBack.png"), $true)

Write-Output "=== Extracting v8 Visual Recovery Baby Fire Dragon Parts ==="
# Full plump chubby belly + authentic upper-flank golden flame swirl (ZERO 0.70x neck pinch!)
Write-Output ([FireDragonV8Extractor]::ExtractCell($babyCore, 2, 2, 0, 0, $false, 8, (Join-Path $babyOut "Baby_Torso.png")))
[FireDragonV8Extractor]::RefineTorsoNeckCapOnly((Join-Path $babyOut "Baby_Torso.png"), 0.37, 0.10, 0.20, 0.105, 224, 34, 20)

# Natural unrotated proud forward Baby_HeadClosed (preserves full round adorable snout!)
Write-Output ([FireDragonV8Extractor]::ExtractCell($babyCore, 2, 2, 0, 1, $false, 8, (Join-Path $babyOut "Baby_HeadClosed.png")))
[FireDragonV8Extractor]::TrimBelowRow((Join-Path $babyOut "Baby_HeadClosed.png"), 328, 8)
[FireDragonV8Extractor]::CarveBabyHeadUpperClean((Join-Path $babyOut "Baby_HeadClosed.png"), (Join-Path $babyOut "Baby_Head.png"))

Write-Output ([FireDragonV8Extractor]::ExtractCell($babyCore, 2, 2, 1, 0, $false, 8, (Join-Path $babyOut "Baby_JawOpen.png")))

# Outward-curving lush flame tail from baby_split_core.jpg (matches Approved Baby Design Sheet Hero!)
Write-Output ([FireDragonV8Extractor]::ExtractCell($babySplit, 2, 2, 1, 1, $false, 8, (Join-Path $babyOut "Baby_Tail.png")))

Write-Output ([FireDragonV8Extractor]::ExtractRegion($babyLimbsV2,   0,   0, 455, 420, $false, 8, (Join-Path $babyOut "Baby_WingNear.png")))
Write-Output ([FireDragonV8Extractor]::ExtractRegion($babyLimbsV2, 465,   0, 455, 420, $false, 8, (Join-Path $babyOut "Baby_WingFar.png")))

# v8 Plump chubby Baby ForeLegs (ZERO StraightenBabyForeLeg flat-brick distortion!)
Write-Output ([FireDragonV8Extractor]::ExtractCell($babyLegs8, 1, 2, 0, 0, $true,  8, (Join-Path $babyOut "Baby_ForeLegNear.png")))
Write-Output ([FireDragonV8Extractor]::ExtractCell($babyLegs8, 1, 2, 0, 1, $false, 8, (Join-Path $babyOut "Baby_ForeLegFar.png")))

Write-Output ([FireDragonV8Extractor]::ExtractCell($babyLimbsV2, 2, 3, 1, 1, $false, 8, (Join-Path $babyOut "Baby_HindLegNear.png")))
Write-Output ([FireDragonV8Extractor]::ExtractCell($babyLimbsV2, 2, 3, 1, 2, $true,  8, (Join-Path $babyOut "Baby_HindLegFar.png")))

[FireDragonV8Extractor]::PrepareSeamlessNearLimb((Join-Path $babyOut "Baby_ForeLegNear.png"), 0.00, 0.26, 224, 34, 22)
[FireDragonV8Extractor]::PrepareSeamlessNearLimb((Join-Path $babyOut "Baby_HindLegNear.png"), 0.00, 0.22, 224, 34, 22)
[FireDragonV8Extractor]::WarmFarLimb((Join-Path $babyOut "Baby_ForeLegFar.png"))
[FireDragonV8Extractor]::WarmFarLimb((Join-Path $babyOut "Baby_HindLegFar.png"))
[FireDragonV8Extractor]::PrepareSeamlessWingRoot((Join-Path $babyOut "Baby_WingNear.png"), 232, 36, 24)
[FireDragonV8Extractor]::PrepareSeamlessTailRoot((Join-Path $babyOut "Baby_Tail.png"), 232, 36, 24)
[FireDragonV8Extractor]::GenerateMouthBack((Join-Path $babyOut "Baby_MouthBack.png"), $false)

Write-Output "=== Generating Pixel-Aligned Eyelid & Hungry Overlays ==="
[FireDragonV8Extractor]::GenerateEyelidsAndHungry(
    (Join-Path $adultOut "Adult_HeadClosed.png"),
    0.456, 0.556, 0.104, 0.128, -24.0, $true,
    [System.Drawing.Color]::FromArgb(255, 244, 62, 26),
    [System.Drawing.Color]::FromArgb(255, 198, 22, 16),
    [System.Drawing.Color]::FromArgb(255, 62, 14, 10),
    (Join-Path $adultOut "Adult_EyelidHalf.png"),
    (Join-Path $adultOut "Adult_EyelidClosed.png"),
    (Join-Path $adultOut "Adult_EyelidHungry.png"))

# Calibrated to unrotated Baby_HeadClosed.png (eye centered right on the glossy round eye!)
[FireDragonV8Extractor]::GenerateEyelidsAndHungry(
    (Join-Path $babyOut "Baby_HeadClosed.png"),
    0.545, 0.520, 0.155, 0.215, -4.0, $false,
    [System.Drawing.Color]::FromArgb(255, 228, 42, 20),
    [System.Drawing.Color]::FromArgb(255, 198, 22, 16),
    [System.Drawing.Color]::FromArgb(255, 62, 14, 10),
    (Join-Path $babyOut "Baby_EyelidHalf.png"),
    (Join-Path $babyOut "Baby_EyelidClosed.png"),
    (Join-Path $babyOut "Baby_EyelidHungry.png"))

Write-Output "Done extracting v8 Visual Recovery Fire Dragon parts."
