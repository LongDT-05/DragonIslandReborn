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

public static class FireDragonV7Extractor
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

                        if (gf > 0.42f && greenExcess > 0.11f && rf < 0.72f)
                        {
                            float alpha = 1.0f - (greenExcess - 0.11f) / 0.20f;
                            if (alpha <= 0.02f)
                            {
                                buf[idx + 0] = buf[idx + 1] = buf[idx + 2] = buf[idx + 3] = 0;
                            }
                            else
                            {
                                alpha = Math.Max(0f, Math.Min(1f, alpha));
                                buf[idx + 3] = (byte)Math.Round(alpha * 255f);
                                buf[idx + 1] = (byte)Math.Round(Math.Min((float)g2, Math.Max((float)r, (float)b) * 0.95f));
                            }
                        }
                        else if (greenExcess > 0.03f && rf < 0.65f)
                        {
                            buf[idx + 1] = (byte)Math.Round(Math.Min((float)g2, Math.Max((float)r, (float)b)));
                        }
                    }
                }

                int[,] labels = new int[w, h];
                int currentLabel = 0, bestLabel = 0, bestCount = 0;
                int[] qx = new int[w * h];
                int[] qy = new int[w * h];

                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        if (labels[x, y] != 0) continue;
                        byte a = buf[y * stride + x * 4 + 3];
                        if (a <= 24) continue;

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

    // Smooth horizontal warp + neck-cap recolor for Adult_Torso (from adult_split_head_torso.jpg)
    // Keeps 100% smooth hand-painted curves and dorsal spines (ZERO straight polygon cuts!),
    // recolors the bright pink top neck oval into solid shaded crimson (ZERO blue neck hole and ZERO rectangular chimney!),
    // and gently tucks the lower rear rump inward so HindLegNear forms the single clean rear haunch like Adult.png!
    public static void RefineAdultTorsoSmooth(string pngPath)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var src = new Bitmap(ms))
        {
            int sw = src.Width, sh = src.Height;
            int dw = (int)Math.Round(sw * 0.90f);
            int dh = sh;

            using (var dst = new Bitmap(dw, dh, PixelFormat.Format32bppArgb))
            {
                float pivot = sw * 0.45f;
                float dstRight = dw - pivot;
                float srcRight = sw - pivot;

                for (int y = 0; y < dh; y++)
                {
                    float ny = (float)y / dh;
                    for (int x = 0; x < dw; x++)
                    {
                        float sx = x <= pivot ? x : (pivot + ((x - pivot) / Math.Max(1f, dstRight)) * srcRight);
                        int ix = Math.Max(0, Math.Min(sw - 1, (int)Math.Round(sx)));
                        Color c = src.GetPixel(ix, y);
                        if (c.A == 0) continue;

                        float nx = (float)x / dw;
                        // Smooth radial recolor over the top neck oval cap (cx=0.28, cy=0.11, rx=0.20, ry=0.11) -> ZERO box edges!
                        float odx = (nx - 0.28f) / 0.20f;
                        float ody = (ny - 0.11f) / 0.115f;
                        float od2 = odx * odx + ody * ody;
                        if (od2 < 1.0f)
                        {
                            float wCap = 1f - od2;
                            wCap = wCap * wCap * (3f - 2f * wCap);
                            float shade = 0.76f + ny * 0.85f;
                            int tr = Math.Min(218, (int)(204 * shade));
                            int tg = Math.Min(42, (int)(26 * shade));
                            int tb = Math.Min(30, (int)(18 * shade));
                            int r = (int)Math.Round(c.R * (1f - wCap * 0.88f) + tr * (wCap * 0.88f));
                            int g2 = (int)Math.Round(c.G * (1f - wCap * 0.88f) + tg * (wCap * 0.88f));
                            int b = (int)Math.Round(c.B * (1f - wCap * 0.88f) + tb * (wCap * 0.88f));
                            c = Color.FromArgb(c.A, r, g2, b);
                        }
                        if (ny < 0.065f)
                        {
                            float t = Math.Max(0f, ny / 0.065f);
                            float s = t * t * (3f - 2f * t);
                            c = Color.FromArgb((int)(c.A * s), c.R, c.G, c.B);
                        }

                        dst.SetPixel(x, y, c);
                    }
                }
                SaveTightlyCropped(dst, pngPath, 8);
            }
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

    // Smooth horizontal teardrop warp + slender upper-neck taper for Baby_Torso (from baby_parts_core.jpg — WITH upper flank flame swirl!).
    // Matches the exact slender neck & cute round belly of fire_dragon_baby_design_sheet.jpg Hero!
    public static void RefineBabyTorsoWithFlankSwirl(string pngPath)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var src = new Bitmap(ms))
        {
            int sw = src.Width, sh = src.Height;
            int dw = sw;
            int dh = sh;

            using (var dst = new Bitmap(dw, dh, PixelFormat.Format32bppArgb))
            {
                float centerCol = sw * 0.42f;

                for (int y = 0; y < dh; y++)
                {
                    float ny = (float)y / dh;
                    // At top of neck (ny=0..0.35), slender width scale = 0.72 -> widens smoothly to 0.90 at belly (ny=0.68)
                    float tNeck = Math.Max(0f, Math.Min(1f, (ny - 0.10f) / 0.55f));
                    float sNeck = tNeck * tNeck * (3f - 2f * tNeck);
                    float leftScale = 0.72f + sNeck * 0.20f;
                    float rightScale = 0.70f + sNeck * 0.14f;

                    for (int x = 0; x < dw; x++)
                    {
                        float dx = x - centerCol;
                        float sx = dx <= 0f ? (centerCol + dx / leftScale) : (centerCol + dx / rightScale);
                        int ix = (int)Math.Round(sx);
                        if (ix < 0 || ix >= sw) continue;
                        Color c = src.GetPixel(ix, y);
                        if (c.A == 0) continue;

                        float nx = (float)x / dw;
                        // Smooth radial recolor over the top neck oval cap -> ZERO box edges!
                        float odx = (nx - 0.42f) / 0.18f;
                        float ody = (ny - 0.10f) / 0.105f;
                        float od2 = odx * odx + ody * ody;
                        if (od2 < 1.0f)
                        {
                            float wCap = 1f - od2;
                            wCap = wCap * wCap * (3f - 2f * wCap);
                            float shade = 0.80f + ny * 0.85f;
                            int tr = Math.Min(234, (int)(222 * shade));
                            int tg = Math.Min(48, (int)(32 * shade));
                            int tb = Math.Min(32, (int)(20 * shade));
                            int r = (int)Math.Round(c.R * (1f - wCap * 0.88f) + tr * (wCap * 0.88f));
                            int g2 = (int)Math.Round(c.G * (1f - wCap * 0.88f) + tg * (wCap * 0.88f));
                            int b = (int)Math.Round(c.B * (1f - wCap * 0.88f) + tb * (wCap * 0.88f));
                            c = Color.FromArgb(c.A, r, g2, b);
                        }
                        if (ny < 0.060f)
                        {
                            float t = Math.Max(0f, ny / 0.060f);
                            float s = t * t * (3f - 2f * t);
                            c = Color.FromArgb((int)(c.A * s), c.R, c.G, c.B);
                        }

                        dst.SetPixel(x, y, c);
                    }
                }
                SaveTightlyCropped(dst, pngPath, 8);
            }
        }
    }

    // Rotates Baby_HeadClosed by a gentle proud nose-up angle (+7.5 deg clockwise in screen space = nose up-left!)
    // so Baby's snout, smile, eye, and horns match the exact proud head tilt of fire_dragon_baby_design_sheet.jpg Hero!
    public static void RotateBitmapInPlace(string pngPath, float angleDeg)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var src = new Bitmap(ms))
        {
            int pad = 36;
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

    // Sculpts Baby_ForeLegNear into a straight, chubby, convex-front vertical baby leg (eliminating BOTH the top-left bulge over the belly AND the mid-shaft dent!)
    public static void StraightenBabyForeLeg(string pngPath)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var src = new Bitmap(ms))
        {
            int w = src.Width, h = bmpH(src);
            using (var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                int[] rowL = new int[h];
                int[] rowR = new int[h];
                for (int y = 0; y < h; y++)
                {
                    int l = w, r = -1;
                    for (int x = 0; x < w; x++)
                    {
                        if (src.GetPixel(x, y).A > 20)
                        {
                            if (x < l) l = x;
                            if (x > r) r = x;
                        }
                    }
                    rowL[y] = l;
                    rowR[y] = r;
                }

                for (int y = 0; y < h; y++)
                {
                    if (rowR[y] <= rowL[y]) continue;
                    float ny = (float)y / h;
                    if (ny < 0.77f)
                    {
                        float t = ny / 0.77f;
                        float convexBulge = (float)Math.Sin(t * Math.PI) * 0.055f;
                        // Smoothly blend from enforce-convex cylinder at top/mid (ny < 0.65) into natural toe width at ny = 0.77
                        float enforce = t < 0.75f ? 1f : (1f - (t - 0.75f) / 0.25f);
                        float idealL = w * (0.25f - convexBulge);
                        float idealR = w * (0.88f + convexBulge * 0.35f);
                        int targetL = (int)Math.Round(idealL * enforce + rowL[y] * (1f - enforce));
                        int targetR = (int)Math.Round(idealR * enforce + rowR[y] * (1f - enforce));
                        float srcSpan = Math.Max(1f, rowR[y] - rowL[y]);
                        float dstSpan = Math.Max(1f, targetR - targetL);

                        for (int x = targetL; x <= targetR && x < w; x++)
                        {
                            if (x < 0) continue;
                            float u = (x - targetL) / dstSpan;
                            int sx = Math.Max(rowL[y], Math.Min(rowR[y], (int)Math.Round(rowL[y] + u * srcSpan)));
                            Color c = src.GetPixel(sx, y);
                            float luma = (0.299f * c.R + 0.587f * c.G + 0.114f * c.B) / 255f;
                            if (u < 0.15f && ny < 0.68f && luma < 0.34f)
                            {
                                c = Color.FromArgb(c.A, 182, 28, 18);
                            }
                            dst.SetPixel(x, y, c);
                        }
                    }
                    else
                    {
                        for (int x = 0; x < w; x++)
                            dst.SetPixel(x, y, src.GetPixel(x, y));
                    }
                }
                dst.Save(pngPath, ImageFormat.Png);
            }
        }
    }
    static int bmpH(Bitmap b) { return b.Height; }

    // Warms and brightens far-side legs so they match the vibrant red/orange far legs on the approved design sheets
    // instead of looking overly dark/brown.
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
                    // Keep dark outer outlines and bright white claws intact; brighten dark-red interior skin!
                    bool isClaw = c.R > 165 && c.G > 135 && c.B > 105;
                    if (luma > 0.18f && !isClaw)
                    {
                        int r = Math.Min(236, (int)Math.Round(c.R * 1.24f + 16));
                        int g2 = Math.Min(110, (int)Math.Round(c.G * 1.18f + 6));
                        int b = Math.Min(75, (int)Math.Round(c.B * 1.05f));
                        bmp.SetPixel(x, y, Color.FromArgb(c.A, r, g2, b));
                    }
                }
            }
            bmp.Save(pngPath, ImageFormat.Png);
        }
    }

    // Carves Baby_Head (HeadUpper) directly from Baby_HeadClosed using a C1-smooth Sin^2 bell curve
    // (derivative == 0 at both ends -> ZERO vertical step or square notch, 100% intact round cheek & identical eyes/horns!).
    public static void CarveBabyHeadSmoothBell(string headClosedPath, string headUpperOutPath)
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

                        // Smooth C1 upper-lip curve on Baby_HeadClosed (456x338) that removes the entire closed smile line
                        // (nx=0.0..0.46) while curving smoothly down around the full chubby right cheek (nx=0.46..0.68):
                        float cutY = 1.05f;
                        if (nx < 0.26f)
                        {
                            float t = nx / 0.26f;
                            float s = t * t * (3f - 2f * t);
                            cutY = 0.79f + s * 0.035f;
                        }
                        else if (nx < 0.47f)
                        {
                            float t = (nx - 0.26f) / 0.21f;
                            float s = t * t * (3f - 2f * t);
                            cutY = 0.825f - s * 0.105f;
                        }
                        else if (nx < 0.68f)
                        {
                            float t = (nx - 0.47f) / 0.21f;
                            float s = t * t * (3f - 2f * t);
                            cutY = 0.720f + s * 0.290f;
                        }

                        if (ny > cutY)
                        {
                            float over = (ny - cutY) * h;
                            if (over <= 2.5f)
                            {
                                float k = 1f - over / 2.5f;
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
                dst.Save(pngPath, ImageFormat.Png);
            }
        }
    }

    public static void SmoothBabyJawLeftTip(string pngPath)
    {
        byte[] bytes = File.ReadAllBytes(pngPath);
        using (var ms = new MemoryStream(bytes))
        using (var bmp = new Bitmap(ms))
        {
            int w = bmp.Width, h = bmp.Height;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if ((float)x / w < 0.08f && (float)y / h < 0.45f)
                        bmp.SetPixel(x, y, Color.Transparent);
            bmp.Save(pngPath, ImageFormat.Png);
        }
    }

    public static void PrepareSeamlessNearLimb(
        string pngPath,
        float cropTopFrac,
        float seamTopFrac,
        float widenX,
        float shortenY,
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
            int dstW = Math.Max(16, (int)Math.Round(rw * widenX));
            int dstH = Math.Max(16, (int)Math.Round((keepH + 8) * shortenY));

            using (var bmp = new Bitmap(dstW, dstH, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(raw, new Rectangle(0, 8, dstW, dstH - 8), new Rectangle(0, cropStartY, rw, keepH), GraphicsUnit.Pixel);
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
                    if (ny > seamTopFrac + 0.14f) continue;
                    int ro = y * stride;
                    for (int x = 0; x < w; x++)
                    {
                        int idx = ro + x * 4;
                        byte a = buf[idx + 3];
                        if (a == 0) continue;

                        byte b = buf[idx + 0], g2 = buf[idx + 1], r = buf[idx + 2];
                        float luma = (0.299f * r + 0.587f * g2 + 0.114f * b) / 255f;

                        bool isPaleBallGlare = ny < seamTopFrac + 0.12f && (b > 58 && g2 > 68 && r > 170) && !(r > 210 && g2 > 140 && b < 75);
                        if (isPaleBallGlare)
                        {
                            float k = Math.Max(0f, Math.Min(1f, 1f - ny / (seamTopFrac + 0.12f)));
                            buf[idx + 2] = (byte)Math.Round(r * (1f - k * 0.85f) + torsoR * (k * 0.85f));
                            buf[idx + 1] = (byte)Math.Round(g2 * (1f - k * 0.85f) + torsoG * (k * 0.85f));
                            buf[idx + 0] = (byte)Math.Round(b * (1f - k * 0.85f) + torsoB * (k * 0.85f));
                        }

                        if (ny < seamTopFrac && luma < 0.28f)
                        {
                            float k = 1f - ny / Math.Max(0.01f, seamTopFrac);
                            float blend = Math.Min(1f, k * 1.45f);
                            buf[idx + 2] = (byte)Math.Round(buf[idx + 2] * (1f - blend) + torsoR * blend);
                            buf[idx + 1] = (byte)Math.Round(buf[idx + 1] * (1f - blend) + torsoG * blend);
                            buf[idx + 0] = (byte)Math.Round(buf[idx + 0] * (1f - blend) + torsoB * blend);
                        }

                        float fadeBand = seamTopFrac * 0.55f;
                        if (ny < fadeBand)
                        {
                            float t = Math.Max(0f, Math.Min(1f, ny / Math.Max(0.01f, fadeBand)));
                            float smooth = t * t * (3f - 2f * t);
                            buf[idx + 2] = (byte)Math.Round(buf[idx + 2] * t + torsoR * (1f - t));
                            buf[idx + 1] = (byte)Math.Round(buf[idx + 1] * t + torsoG * (1f - t));
                            buf[idx + 0] = (byte)Math.Round(buf[idx + 0] * t + torsoB * (1f - t));
                            buf[idx + 3] = (byte)Math.Round(a * smooth);
                        }
                    }
                }

                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
                bmp.UnlockBits(data);
                bmp.Save(pngPath, ImageFormat.Png);
            }
        }
    }

    // Blends ONLY the bottom-left 15% shoulder tip of WingNear into torso crimson (zero pale pink glare, zero dark cap outline)
    // so WingNear can sit at SortingOrder = 5 (full membrane & wing arm visible like the design sheet!) without any sticker seam!
    // Removes the round ball-socket cap on the left root of Baby_Tail / Adult_Tail so the tail flows smoothly out of the rump!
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
                    if (nx > 0.24f) continue;
                    Color c = bmp.GetPixel(x, y);
                    if (c.A == 0) continue;

                    float t = nx / 0.24f;
                    float s = t * t * (3f - 2f * t);
                    int r = (int)Math.Round(c.R * s + torsoR * (1f - s));
                    int g2 = (int)Math.Round(c.G * s + torsoG * (1f - s));
                    int b = (int)Math.Round(c.B * s + torsoB * (1f - s));
                    int a = nx < 0.12f ? (int)Math.Round(c.A * (nx / 0.12f)) : c.A;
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

                    // Radial distance from bottom-left root tip (nx=0.05, ny=0.92)
                    float dx = (nx - 0.05f) / 0.16f;
                    float dy = (ny - 0.92f) / 0.20f;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d < 1.0f)
                    {
                        float k = 1f - d;
                        float s = k * k * (3f - 2f * k);
                        int r = (int)Math.Round(c.R * (1f - s * 0.90f) + torsoR * (s * 0.90f));
                        int g2 = (int)Math.Round(c.G * (1f - s * 0.90f) + torsoG * (s * 0.90f));
                        int b = (int)Math.Round(c.B * (1f - s * 0.90f) + torsoB * (s * 0.90f));
                        int a = d < 0.45f ? (int)Math.Round(c.A * (d / 0.45f)) : c.A;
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
                        glowPath.AddEllipse(w * 0.45f, h * 0.22f, w * 0.42f, h * 0.52f);
                        using (var pgb = new PathGradientBrush(glowPath))
                        {
                            pgb.CenterColor = Color.FromArgb(165, 255, 118, 28);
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

    public static void GenerateEyelids(
        string headPath,
        float eyeCx, float eyeCy, float eyeRx, float eyeRy,
        float eyeAngleDeg,
        Color lidTopColor, Color lidBotColor, Color lashColor,
        string halfOutPath, string closedOutPath)
    {
        using (var head = new Bitmap(headPath))
        {
            int w = head.Width, h = head.Height;
            float cx = eyeCx * w, cy = eyeCy * h;
            float rx = eyeRx * w, ry = eyeRy * h;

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
$babyCore    = Join-Path $gen "baby_parts_core.jpg"
$babySplit   = Join-Path $gen "baby_split_core.jpg"
$babyLimbsV2 = Join-Path $gen "baby_chubby_limbs.jpg"

Write-Output "=== Extracting v7 Smooth Reference-Matched Adult Fire Dragon Parts ==="
Write-Output ([FireDragonV7Extractor]::ExtractCell($adultCore, 2, 2, 0, 1, $false, 8, (Join-Path $adultOut "Adult_HeadClosed.png")))
Write-Output ([FireDragonV7Extractor]::ExtractRegion($adultSplit,   0,   0, 585, 515, $false, 8, (Join-Path $adultOut "Adult_HeadUpper.png")))
Write-Output ([FireDragonV7Extractor]::ExtractRegion($adultSplit,   0, 515, 455, 505, $false, 8, (Join-Path $adultOut "Adult_JawLower.png")))
Write-Output ([FireDragonV7Extractor]::ExtractRegion($adultSplit, 465, 200, 555, 620, $false, 8, (Join-Path $adultOut "Adult_Torso.png")))
[FireDragonV7Extractor]::RefineAdultTorsoSmooth((Join-Path $adultOut "Adult_Torso.png"))

Write-Output ([FireDragonV7Extractor]::ExtractCell($adultCore, 2, 2, 1, 1, $false, 8, (Join-Path $adultOut "Adult_Tail.png")))
Write-Output ([FireDragonV7Extractor]::ExtractCell($adultLimbs, 2, 3, 0, 0, $false, 8, (Join-Path $adultOut "Adult_WingNear.png")))
Write-Output ([FireDragonV7Extractor]::ExtractCell($adultLimbs, 2, 3, 0, 1, $true,  8, (Join-Path $adultOut "Adult_WingFar.png")))
Write-Output ([FireDragonV7Extractor]::ExtractCell($adultLimbs, 2, 3, 0, 2, $false, 8, (Join-Path $adultOut "Adult_ForeLegNear.png")))
Write-Output ([FireDragonV7Extractor]::ExtractCell($adultLimbs, 2, 3, 1, 0, $false, 8, (Join-Path $adultOut "Adult_ForeLegFar.png")))
Write-Output ([FireDragonV7Extractor]::ExtractCell($adultLimbs, 2, 3, 1, 1, $false, 8, (Join-Path $adultOut "Adult_HindLegNear.png")))
Write-Output ([FireDragonV7Extractor]::ExtractCell($adultLimbs, 2, 3, 1, 2, $false, 8, (Join-Path $adultOut "Adult_HindLegFar.png")))

[FireDragonV7Extractor]::PrepareSeamlessNearLimb((Join-Path $adultOut "Adult_ForeLegNear.png"), 0.17, 0.25, 1.00, 1.00, 218, 28, 22)
[FireDragonV7Extractor]::PrepareSeamlessNearLimb((Join-Path $adultOut "Adult_HindLegNear.png"), 0.00, 0.20, 1.00, 1.00, 218, 28, 22)
[FireDragonV7Extractor]::WarmFarLimb((Join-Path $adultOut "Adult_ForeLegFar.png"))
[FireDragonV7Extractor]::WarmFarLimb((Join-Path $adultOut "Adult_HindLegFar.png"))
[FireDragonV7Extractor]::PrepareSeamlessWingRoot((Join-Path $adultOut "Adult_WingNear.png"), 218, 28, 22)
[FireDragonV7Extractor]::PrepareSeamlessTailRoot((Join-Path $adultOut "Adult_Tail.png"), 218, 28, 22)
[FireDragonV7Extractor]::GenerateMouthBack((Join-Path $adultOut "Adult_MouthBack.png"), $true)

Write-Output "=== Extracting v7 Smooth Reference-Matched Baby Fire Dragon Parts ==="
# Baby_Torso from baby_parts_core.jpg (WITH the authentic upper-flank golden flame swirl!), smoothly teardrop-warped!
Write-Output ([FireDragonV7Extractor]::ExtractCell($babyCore, 2, 2, 0, 0, $false, 8, (Join-Path $babyOut "Baby_Torso.png")))
[FireDragonV7Extractor]::RefineBabyTorsoWithFlankSwirl((Join-Path $babyOut "Baby_Torso.png"))

# Baby_HeadClosed + proud nose-up tilt (+9.5 deg) + C1-smooth Sin^2 carved Baby_Head (100% identical face/eye/horns/cheek!)
Write-Output ([FireDragonV7Extractor]::ExtractCell($babyCore, 2, 2, 0, 1, $false, 8, (Join-Path $babyOut "Baby_HeadClosed.png")))
[FireDragonV7Extractor]::TrimBelowRow((Join-Path $babyOut "Baby_HeadClosed.png"), 330, 8)
[FireDragonV7Extractor]::RotateBitmapInPlace((Join-Path $babyOut "Baby_HeadClosed.png"), 9.5)
[FireDragonV7Extractor]::CarveBabyHeadSmoothBell((Join-Path $babyOut "Baby_HeadClosed.png"), (Join-Path $babyOut "Baby_Head.png"))

Write-Output ([FireDragonV7Extractor]::ExtractCell($babyCore, 2, 2, 1, 0, $false, 8, (Join-Path $babyOut "Baby_JawOpen.png")))

# Use baby_parts_core.jpg bottom-right for Baby_Tail (has the BIG lush tail flame matching the design sheet!)
Write-Output ([FireDragonV7Extractor]::ExtractCell($babyCore, 2, 2, 1, 1, $false, 8, (Join-Path $babyOut "Baby_Tail.png")))
Write-Output ([FireDragonV7Extractor]::ExtractRegion($babyLimbsV2,   0,   0, 455, 420, $false, 8, (Join-Path $babyOut "Baby_WingNear.png")))
Write-Output ([FireDragonV7Extractor]::ExtractRegion($babyLimbsV2, 465,   0, 455, 420, $false, 8, (Join-Path $babyOut "Baby_WingFar.png")))
Write-Output ([FireDragonV7Extractor]::ExtractRegion($babyLimbsV2, 920,   0, 344, 420, $true,  8, (Join-Path $babyOut "Baby_ForeLegNear.png")))
Write-Output ([FireDragonV7Extractor]::ExtractCell($babyLimbsV2, 2, 3, 1, 0, $false, 8, (Join-Path $babyOut "Baby_ForeLegFar.png")))
Write-Output ([FireDragonV7Extractor]::ExtractCell($babyLimbsV2, 2, 3, 1, 1, $false, 8, (Join-Path $babyOut "Baby_HindLegNear.png")))
Write-Output ([FireDragonV7Extractor]::ExtractCell($babyLimbsV2, 2, 3, 1, 2, $true,  8, (Join-Path $babyOut "Baby_HindLegFar.png")))

[FireDragonV7Extractor]::StraightenBabyForeLeg((Join-Path $babyOut "Baby_ForeLegNear.png"))
[FireDragonV7Extractor]::PrepareSeamlessNearLimb((Join-Path $babyOut "Baby_ForeLegNear.png"), 0.08, 0.28, 1.15, 0.88, 232, 36, 24)
[FireDragonV7Extractor]::PrepareSeamlessNearLimb((Join-Path $babyOut "Baby_HindLegNear.png"), 0.00, 0.22, 1.00, 1.00, 232, 36, 24)
[FireDragonV7Extractor]::WarmFarLimb((Join-Path $babyOut "Baby_ForeLegFar.png"))
[FireDragonV7Extractor]::WarmFarLimb((Join-Path $babyOut "Baby_HindLegFar.png"))
[FireDragonV7Extractor]::PrepareSeamlessWingRoot((Join-Path $babyOut "Baby_WingNear.png"), 232, 36, 24)
[FireDragonV7Extractor]::PrepareSeamlessTailRoot((Join-Path $babyOut "Baby_Tail.png"), 232, 36, 24)
[FireDragonV7Extractor]::GenerateMouthBack((Join-Path $babyOut "Baby_MouthBack.png"), $false)

Write-Output "=== Generating Eyelid Overlays ==="
[FireDragonV7Extractor]::GenerateEyelids(
    (Join-Path $adultOut "Adult_HeadClosed.png"),
    0.456, 0.556, 0.104, 0.128, -24.0,
    [System.Drawing.Color]::FromArgb(255, 244, 62, 26),
    [System.Drawing.Color]::FromArgb(255, 198, 22, 16),
    [System.Drawing.Color]::FromArgb(255, 62, 14, 10),
    (Join-Path $adultOut "Adult_EyelidHalf.png"),
    (Join-Path $adultOut "Adult_EyelidClosed.png"))

[FireDragonV7Extractor]::GenerateEyelids(
    (Join-Path $babyOut "Baby_HeadClosed.png"),
    0.538, 0.556, 0.148, 0.212, 3.0,
    [System.Drawing.Color]::FromArgb(255, 248, 66, 28),
    [System.Drawing.Color]::FromArgb(255, 206, 24, 18),
    [System.Drawing.Color]::FromArgb(255, 62, 14, 10),
    (Join-Path $babyOut "Baby_EyelidHalf.png"),
    (Join-Path $babyOut "Baby_EyelidClosed.png"))

Write-Output "Done extracting v7 smooth Fire Dragon parts."
