using System;
using System.Collections.Generic;
using UnityEngine;
using Page = DragonIslandReborn.BreedingReview.Page;
using PodState = DragonIslandReborn.BreedingReview.PodState;

namespace DragonIslandReborn
{
    public sealed partial class IslandConstruction
    {
        readonly BreedingReview breeding = new BreedingReview();
        readonly Dictionary<string, Texture2D> breedingArt = new Dictionary<string, Texture2D>();
        readonly Texture2D[] eggLevels = new Texture2D[BreedingReview.MaxLevel];
        static readonly string[] MedicineArt = { "MedicineGreen", "MedicineBlue", "MedicineViolet", "MedicineRed" };
        static readonly Color CyanLight = new Color(.40f,.95f,1f);
        static readonly Color AmberLight = new Color(1f,.77f,.39f);
        static readonly Color[] StarColors = {
            new Color(.74f,1f,.52f), new Color(.77f,.70f,1f),
            new Color(.49f,.91f,1f), new Color(1f,.69f,.85f), new Color(1f,.88f,.47f)
        };
        static readonly string[] MedicineColors = { "B0EF80", "FFB783", "F4A2FF", "88ECFF" };
        GUIStyle reviewLeft, reviewMuted, reviewCenter, reviewBig, reviewRich, reviewBadge, lifeHeading, lifeText, lifeValue, lifeRarity;
        bool reviewError;
        Vector2 bagScroll;
        string reviewNotice;
        float reviewNoticeUntil;
        float resultGlowUntil;

        void LoadBreedingArt()
        {
            foreach (string key in new[] {
                "Adult", "Baby", "Egg", "Incubator", "Crystal", "BonBon", "Kobe",
                "MedicineGreen", "MedicineBlue", "MedicineViolet", "MedicineRed", "MedicineGold", "LifeShard",
                "Star", "HeartMedallion", "Heart", "LockedIncubator", "LifeCavern", "LifeFrame", "LifeInset",
                "EggNestClean", "EggEmission", "LifeCoreLoop", "BreedingCast", "LifeArrow", "Hourglass"
            })
                breedingArt[key] = Resources.Load<Texture2D>("IslandPrototype/Breeding/" + key);
            for (int i = 0; i < eggLevels.Length; i++)
                eggLevels[i] = Resources.Load<Texture2D>($"IslandPrototype/Breeding/Egg{i+1:00}");
        }

        void BreedingStyles()
        {
            if (reviewLeft != null) return;
            reviewLeft = new GUIStyle(detail) { alignment = TextAnchor.MiddleLeft, fontSize = 16 };
            reviewMuted = new GUIStyle(reviewLeft) { fontSize = 14, wordWrap = true,
                normal = { textColor = new Color(.72f,.85f,.85f) } };
            reviewCenter = new GUIStyle(center) { wordWrap = true };
            reviewRich = new GUIStyle(reviewCenter) { richText = true };
            reviewBadge = new GUIStyle(action) { fontSize = 16, wordWrap = false };
            lifeHeading = new GUIStyle(reviewBadge) { fontSize = 21,
                normal = { textColor = new Color(1f,.77f,.38f) } };
            lifeText = new GUIStyle(reviewBadge) { fontSize = 16, alignment = TextAnchor.MiddleLeft };
            lifeValue = new GUIStyle(reviewBadge) { fontSize = 18, richText = true };
            lifeRarity = new GUIStyle(reviewBadge) { fontSize = 14, richText = true };
            reviewBig = new GUIStyle(action) { fontSize = 32, normal = { textColor = new Color(1f,.84f,.46f) } };
        }

        bool DrawBreedingTrigger()
        {
            if (!GUI.Button(EggTrigger,new GUIContent("", "Trứng Lai"),GUIStyle.none)) return false;
            breeding.ShowMain();
            reviewNotice = null;
            return true;
        }

        void DrawBreedingReview()
        {
            BreedingStyles();
            float time = Time.unscaledTime;
            bool wasCasting = breeding.Casting;
            breeding.Advance(time);
            if (wasCasting && !breeding.Casting) resultGlowUntil = time+.65f;
            Page page = breeding.CurrentPage;
            bool life = page == Page.Life || page == Page.Breakthrough;
            if (life) DrawIncubationBehindLife(time);
            string heading = page switch {
                Page.Pair or Page.Result => "Lai Rồng", Page.Sale => "Bán Rồng",
                Page.Upgrade => "Nâng Cấp Trứng", Page.Incubate => "Lồng Ấp Rồng",
                Page.Life => "Tầng Sinh Mệnh", _ => "Đột Phá Sinh Mệnh"
            };
            float width = page == Page.Sale ? 490 : life ? 480 : page == Page.Upgrade ? 698 : 866;
            float height = page == Page.Sale ? 392 : life ? 632 : page == Page.Upgrade ? 423 : 520;
            Rect box = life ? DrawLifeFrame(page) : Panel(width,height,heading);
            if (window != Window.Breeding) return;
            Rect bar = new Rect(box.x+31,box.y+42,box.width-62,53);
            Rect body = life ? new Rect(box.x+15,box.y+102,450,506) : ReviewContent(box);
            Rect right = new Rect(bar.xMax-139,bar.y,139,bar.height);
            Rect left = new Rect(right.x-148,bar.y,139,bar.height);
            if (page == Page.Pair || page == Page.Result)
            {
                if (ReviewButton(left,"Nâng cấp Trứng",!breeding.Casting)) breeding.Show(Page.Upgrade);
                if (ReviewButton(right,"Ấp Rồng",!breeding.Casting)) breeding.Show(Page.Incubate);
            }
            else if (!life)
            {
                if (ReviewButton(right,"Quay lại"))
                {
                    if (page == Page.Sale) breeding.Show(Page.Result);
                    else breeding.ShowMain();
                }
                if (page == Page.Incubate && ReviewButton(left,"Tầng Sinh Mệnh")) breeding.Show(Page.Life);
            }
            if (breeding.CurrentPage != page) { reviewNotice = null; return; }
            switch (page)
            {
                case Page.Pair:
                case Page.Result: DrawBreedingPair(body,time,page == Page.Result); break;
                case Page.Sale: DrawBreedingSale(body); break;
                case Page.Upgrade: DrawEggUpgrade(body); break;
                case Page.Incubate: DrawBreedingIncubation(body,time); break;
                case Page.Life: DrawLifeTier(body); break;
                case Page.Breakthrough: DrawLifeBreakthrough(body); break;
            }
            bool hasNotice = time < reviewNoticeUntil && !string.IsNullOrEmpty(reviewNotice);
            if (hasNotice)
            {
                Color previous = GUI.color;
                Rect message = life ? new Rect(body.x+10,body.y+177,body.width-20,27)
                    : new Rect(bar.x,box.yMax-35,bar.width,23);
                if (life) Fill(message,new Color(.025f,.055f,.08f,.94f),0,8);
                if (reviewError) GUI.color = new Color(1f,.43f,.44f);
                GUI.Label(message,reviewNotice,systemNotice);
                GUI.color = previous;
            }
        }

        static Rect ReviewContent(Rect box) => new Rect(box.x+31,box.y+99,box.width-62,box.height-135);

        void DrawIncubationBehindLife(double time)
        {
            bool enabled = GUI.enabled;
            GUI.enabled = false;
            DrawBreedingIncubation(ReviewContent(Panel(866,520,"Lồng Ấp Rồng")),time);
            GUI.enabled = enabled;
            Fill(new Rect(0,0,1280,720),new Color(.005f,.01f,.02f,.56f));
        }

        void DrawBreedingPair(Rect body,float time,bool result)
        {
            Rect chamber = new Rect(body.x,body.y,505,176);
            Recess(chamber,false);
            Rect left = new Rect(chamber.x+11,chamber.y+12,142,152);
            Rect right = new Rect(chamber.xMax-153,chamber.y+12,142,152);
            bool editable = !result && !breeding.Casting;
            var mouse = Event.current.mousePosition;
            Recess(left,editable && breeding.Parent(0) >= 0 && left.Contains(mouse));
            Recess(right,editable && breeding.Parent(1) >= 0 && right.Contains(mouse));
            float phase = breeding.Casting ? Mathf.Clamp01(breeding.CastAge(time)/BreedingReview.CastDuration) : 0f;
            if (breeding.Casting) DrawCastingThreads(chamber,phase,false);
            DrawParent(left,0,editable);
            DrawParent(right,1,editable);

            Vector2 focus = chamber.center;
            BreedingIcon(At(focus,142),"HeartMedallion");
            if (result)
            {
                float fade = Mathf.Clamp01((resultGlowUntil-time)/.65f);
                if (fade > 0f && !breeding.Baby.Blessed) ReviewGlow(focus,78,AmberLight,.40f*fade);
                BreedingIcon(At(focus,82),"Baby");
                DrawResultStars(focus,breeding.Baby.Stars,time);
                if (fade > 0f && breeding.Baby.Blessed) DrawBlessingFlare(focus,fade);
            }
            else
            {
                float arrival = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.70f,.96f,phase));
                float beat = Mathf.Sin(time*2.5f)*1.8f*(1f-arrival);
                if (arrival > 0f) ReviewGlow(focus,78,AmberLight,.4f*arrival);
                BreedingIcon(At(focus,75+beat+5f*arrival),"Heart");
                if (breeding.Casting) DrawCastingThreads(chamber,phase,true);
            }

            float rightX = chamber.xMax+11;
            Rect cap = new Rect(rightX,body.y,body.xMax-rightX,98);
            Recess(cap,false);
            string summary = result ? "Kết quả lai\n"+PurpleStars(breeding.Baby.Stars)
                : "Nhà ấp trứng cấp "+breeding.Level+"\ncó thể lai ra rồng tối đa\n"+PurpleStars(BreedingReview.Limits[breeding.Level-1]);
            GUI.Label(new Rect(cap.x+12,cap.y+6,cap.width-24,cap.height-12),summary,reviewRich);
            GUI.Label(new Rect(cap.x,cap.yMax,cap.width,32),"Có thể lai ra",reviewCenter);
            Rect outcomes = new Rect(cap.x,cap.yMax+32,cap.width,body.yMax-cap.yMax-32);
            Recess(outcomes,false);
            if (breeding.HasPair)
                BreedingIcon(At(new Vector2(outcomes.center.x,outcomes.y+64),86),"Baby");

            if (result)
            {
                if (ReviewButton(new Rect(body.x+25,chamber.yMax+3,202,48),"Bán Rồng",true,"button-gold"))
                    breeding.Show(Page.Sale);
                if (ReviewButton(new Rect(body.x+276,chamber.yMax+3,202,48),"Cất Rồng") && breeding.StoreBaby())
                {
                    bagScroll = Vector2.zero;
                    ReviewNotice("Đã cất Baby vào Túi chứa rồng.");
                    return;
                }
                DrawBlessing(new Rect(body.x,chamber.yMax+53,chamber.width,58),time);
                DrawParentDeck(new Rect(body.x,chamber.yMax+119,chamber.width,82),true);
                return;
            }

            Rect costs = new Rect(body.x,chamber.yMax+8,chamber.width,63);
            Recess(costs,false);
            GUI.Label(new Rect(costs.x+12,costs.y+5,246,22),"Cần",reviewLeft);
            GUI.Label(new Rect(costs.x+12,costs.y+26,260,31),"Nguyên liệu lai chờ bảng cân bằng.",reviewMuted);
            if (ReviewButton(new Rect(costs.xMax-172,costs.y+3,159,57),
                breeding.Casting ? "Đang lai…" : "Lai Rồng",breeding.HasPair && !breeding.Casting,"button-gold"))
                breeding.TryStart(time);
            DrawParentDeck(new Rect(body.x,costs.yMax+9,chamber.width,102),false);
        }

        void DrawBlessing(Rect rect,float time)
        {
            bool blessed = breeding.Baby.Blessed;
            bool enough = breeding.Crystals >= BreedingReview.BlessingCost;
            Recess(rect,false);
            BreedingIcon(new Rect(rect.x+12,rect.y+7,38,44),"Crystal");
            GUI.Label(new Rect(rect.x+54,rect.y+3,220,22),"Huyền Tinh cần / hiện có",reviewLeft);
            string amount = blessed ? "Đã chúc phúc" : Number(BreedingReview.BlessingCost)+" / "+
                $"<color=#{(enough ? "A8F2B7" : "FF696D")}>{Number(breeding.Crystals)}</color>";
            GUI.Label(new Rect(rect.x+53,rect.y+24,173,29),amount,reviewRich);
            if (!blessed && !enough)
            {
                Rect warning = new Rect(rect.x+239,rect.y+18,23,23);
                Circle(warning,new Color(.67f,.14f,.19f));
                GUI.Label(warning,"!",reviewBadge);
                if (ReviewHit(warning,true)) ReviewNotice("Không đủ Huyền Tinh.",true);
            }
            if (ReviewButton(new Rect(rect.xMax-176,rect.y+3,166,52),"Chúc Phúc",!blessed,"button-violet"))
            {
                if (breeding.TryBless())
                {
                    resultGlowUntil = time+.65f;
                    ReviewNotice("Chúc Phúc thành công.");
                }
                else ReviewNotice("Không đủ Huyền Tinh.",true);
            }
        }

        void DrawParentDeck(Rect row,bool result)
        {
            float width = (row.width-24)/4;
            for (int i = 0; i < BreedingReview.Adults.Length; i++)
            {
                Rect card = new Rect(row.x+i*(width+8),row.y,width,row.height);
                bool visible = !breeding.IsSelected(i);
                bool canSelect = visible && !result && !breeding.HasPair && !breeding.Casting;
                Recess(card,canSelect && card.Contains(Event.current.mousePosition));
                if (visible)
                {
                    BreedingIcon(At(new Vector2(card.center.x,card.center.y+7),card.height-19),"Adult");
                    DrawStarBadge(card,BreedingReview.Adults[i].Stars);
                }
                if (ReviewHit(card,canSelect)) breeding.SelectParent(i);
            }
        }

        void DrawParent(Rect slot,int index,bool editable)
        {
            int id = breeding.Parent(index);
            bool canClear = id >= 0 && editable;
            if (id < 0)
                GUI.Label(new Rect(slot.x+9,slot.y,slot.width-18,slot.height),"Chọn rồng để lai",reviewCenter);
            else
            {
                // The approved Adult sprite faces left. Mirror the left slot so both face the center.
                BreedingIcon(At(new Vector2(slot.center.x,slot.center.y+9),108),"Adult",index == 0);
                DrawStarBadge(slot,BreedingReview.Adults[id].Stars);
            }
            if (ReviewHit(slot,canClear)) breeding.ClearParent(index);
        }

        void DrawStarBadge(Rect card,int count)
        {
            Rect badge = new Rect(card.xMax-58,card.y+6,50,24);
            Fill(badge,new Color(.052f,.105f,.16f,.92f),0,8);
            GUI.Label(new Rect(badge.x+3,badge.y,25,24),count.ToString(),reviewBadge);
            DrawBreedingStar(new Rect(badge.xMax-22,badge.y+1,21,21),StarColors[4]);
        }

        void DrawResultStars(Vector2 center,int count,float time)
        {
            float progress = Mathf.Clamp01(1f-(resultGlowUntil-time)/.65f);
            int shown = Mathf.Clamp(Mathf.CeilToInt(count*progress),1,count);
            for (int i = 0; i < shown; i++)
            {
                float angle = i*Mathf.PI*2/30-Mathf.PI/2;
                var point = center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*69;
                DrawBreedingStar(At(point,16),StarColors[i/6]);
            }
        }

        void DrawBreedingStar(Rect rect,Color tint)
        {
            Color previous = GUI.color;
            GUI.color = tint;
            BreedingIcon(rect,"Star");
            GUI.color = previous;
        }

        void DrawBlessingFlare(Vector2 focus,float fade)
        {
            if (Event.current.type != EventType.Repaint) return;
            ReviewGlow(focus,112-24*fade,AmberLight,.65f*fade);
            for (int i = 0; i < 10; i++)
            {
                float angle = i*Mathf.PI/5;
                Vector2 at = focus+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(52+27*(1-fade));
                ReviewSpark(at,6+i%4,StarColors[i%StarColors.Length],fade);
            }
        }

        void DrawBreedingSale(Rect body)
        {
            Rect dragon = new Rect(body.x+9,body.y,body.width-18,166);
            Recess(dragon,false);
            BreedingIcon(At(new Vector2(dragon.center.x,dragon.y+61),103),"Baby");
            DrawStarBadge(dragon,breeding.Baby.Stars);
            GUI.Label(new Rect(dragon.x,dragon.y+114,dragon.width,43),CurrencyAmount(breeding.SalePrice)+" vàng",reviewBig);
            if (ReviewButton(new Rect(body.x+22,dragon.yMax+10,174,57),"Giữ lại")) breeding.Show(Page.Result);
            if (ReviewButton(new Rect(body.xMax-196,dragon.yMax+10,174,57),"Xác nhận bán",true,"button-gold"))
            {
                int price = breeding.SellBaby();
                ReviewNotice("Đã bán Baby với giá "+CurrencyAmount(price)+" vàng.");
            }
        }

        void DrawEggUpgrade(Rect body)
        {
            int level = breeding.Level;
            float width = (body.width-55)/2;
            if (level == BreedingReview.MaxLevel)
            {
                DrawEggUpgradeCard(new Rect(body.center.x-width/2,body.y+12,width,174),level,"Cấp tối đa",false);
                GUI.Label(new Rect(body.x,body.y+194,body.width,44),"Đã đạt cấp tối đa.",reviewCenter);
                return;
            }
            DrawEggUpgradeCard(new Rect(body.x,body.y,width,159),level,"Hiện tại",false);
            DrawEggUpgradeCard(new Rect(body.xMax-width,body.y,width,159),level+1,"Sau nâng cấp",true);
            GUI.Label(new Rect(body.center.x-26,body.y+50,52,54),"›",reviewBig);
            DrawEggPayment(new Rect(body.x,body.y+165,width,96),level,false);
            DrawEggPayment(new Rect(body.xMax-width,body.y+165,width,96),level,true);
        }

        void DrawEggPayment(Rect area,int level,bool diamond)
        {
            int chance = BreedingReview.UpgradeChance(level,diamond);
            GUI.Label(new Rect(area.x,area.y,area.width,28),
                $"Tỉ lệ thành công  <color=#A8F2B7>{chance}%</color>",reviewRich);
            Rect button = new Rect(area.center.x-96,area.y+27,192,66);
            string amount = CurrencyAmount((diamond ? BreedingReview.Diamonds : BreedingReview.Gold)[level-1]);
            if (!Button(button,amount,well,diamond ? "diamond" : "goldcoin")) return;
            var result = breeding.TryUpgrade(diamond,UnityEngine.Random.Range(0,100));
            switch (result)
            {
                case BreedingReview.UpgradeResult.Success: ReviewNotice("Đã nâng Trứng lên cấp "+breeding.Level+"."); break;
                case BreedingReview.UpgradeResult.Failed: ReviewNotice("Nâng cấp thất bại.",true); break;
                case BreedingReview.UpgradeResult.InsufficientFunds:
                    ReviewNotice(diamond ? "Không đủ kim cương." : "Không đủ vàng.",true); break;
            }
        }

        void DrawEggUpgradeCard(Rect box,int level,string label,bool next)
        {
            Recess(box,false,next);
            GUI.Label(new Rect(box.x,box.y+6,box.width,26),label+" · Cấp "+level,reviewCenter);
            DrawLevelEgg(new Rect(box.center.x-42,box.y+30,84,82),level);
            GUI.Label(new Rect(box.x,box.y+112,box.width,34),
                "Lai tối đa "+PurpleStars(BreedingReview.Limits[level-1]),reviewRich);
        }

        void DrawBreedingIncubation(Rect body,double time)
        {
            Rect podArea = new Rect(body.x,body.y,506,183);
            Recess(podArea,false);
            for (int i = 0; i < 3; i++)
                DrawIncubator(new Rect(podArea.x+8+i*165,podArea.y+8,159,167),i,time);

            Rect resources = new Rect(body.x,podArea.yMax+12,podArea.width,94);
            Recess(resources,false);
            GUI.Label(new Rect(resources.x+13,resources.y+5,resources.width-26,22),"Kẹo cần / hiện có",reviewLeft);
            CandyLine(resources,"BonBon","Kẹo Bòn Bon",breeding.BonBonCost,breeding.BonBon,27);
            CandyLine(resources,"Kobe","Kẹo Kobe",BreedingReview.KobeCost,breeding.Kobe,57);
            Rect start = new Rect(resources.center.x-93,resources.yMax+8,186,61);
            if (ReviewButton(start,"Ấp Rồng",breeding.Status(breeding.ActivePod,time) == PodState.Selected,"button-gold"))
            {
                if (breeding.TryIncubate(time)) ReviewNotice("Đã bắt đầu ấp.");
                else ReviewNotice("Không đủ kẹo để ấp rồng.",true);
            }

            Rect bagTitle = new Rect(podArea.xMax+11,body.y,body.xMax-podArea.xMax-11,33);
            Recess(bagTitle,false,true);
            GUI.Label(bagTitle,"Túi chứa rồng",reviewBadge);
            Rect bag = new Rect(bagTitle.x,bagTitle.yMax+5,bagTitle.width,body.yMax-bagTitle.yMax-5);
            Recess(bag,false);
            Rect viewport = new Rect(bag.x+8,bag.y+8,bag.width-16,bag.height-16);
            float contentWidth = viewport.width-16;
            float cardWidth = (contentWidth-7)/2;
            float contentHeight = ((breeding.Bag.Count+1)/2)*92;
            bagScroll = GUI.BeginScrollView(viewport,bagScroll,new Rect(0,0,contentWidth,contentHeight));
            for (int i = 0; i < breeding.Bag.Count; i++)
            {
                var dragon = breeding.Bag[i];
                Rect card = new Rect((i%2)*(cardWidth+7),(i/2)*92,cardWidth,86);
                bool reserved = breeding.IsReserved(dragon);
                Recess(card,breeding.Pod(breeding.ActivePod) == dragon);
                Color previous = GUI.color;
                if (reserved) GUI.color = new Color(1,1,1,.43f);
                BreedingIcon(At(new Vector2(card.center.x,card.center.y+8),68),dragon.IsAdult ? "Adult" : "Baby");
                GUI.color = previous;
                DrawStarBadge(card,dragon.Stars);
                if (ReviewHit(card,!dragon.IsAdult && !reserved && breeding.CanAssign)) breeding.AssignToPod(dragon);
            }
            GUI.EndScrollView();
        }

        void DrawIncubator(Rect card,int index,double time)
        {
            PodState state = breeding.Status(index,time);
            bool isLocked = state == PodState.Locked;
            Recess(card,!isLocked && index == breeding.ActivePod);
            Vector2 at = new Vector2(card.center.x,card.y+70);
            BreedingIcon(At(at,125),isLocked ? "LockedIncubator" : "Incubator");
            var dragon = breeding.Pod(index);
            if (dragon != null)
            {
                bool ready = state == PodState.Ready;
                int stars = ready ? Mathf.Min(dragon.Stars+1,BreedingReview.MaxDragonStars) : dragon.Stars;
                if (ready) ReviewGlow(at,94,AmberLight,.42f);
                BreedingIcon(At(at+new Vector2(0,-10),56),ready ? "Adult" : "Baby");
                DrawStarBadge(card,stars);
            }
            if (state == PodState.Incubating && Event.current.type == EventType.Repaint)
            {
                ReviewGlow(at+new Vector2(0,-9),105,CyanLight,.35f+Mathf.Sin((float)time*4)*.10f);
                for (int i = 0; i < 5; i++)
                {
                    float a = (float)time*1.9f+i*1.25664f;
                    ReviewSpark(at+new Vector2(Mathf.Cos(a)*36,Mathf.Sin(a)*32-8),6,CyanLight,.82f);
                }
            }
            if (ReviewHit(isLocked ? card : new Rect(card.x,card.y,card.width,124),true))
            {
                if (isLocked) ReviewNotice("Mở lồng khi đạt Đột phá "+BreedingReview.Breakthroughs[index]+".");
                else breeding.SelectPod(index);
            }
            if (isLocked) return;
            if (state == PodState.Incubating)
            {
                var remaining = TimeSpan.FromSeconds(Math.Ceiling(breeding.Remaining(index,time)));
                GUI.Label(new Rect(card.x,card.y+132,card.width,27),$"{(int)remaining.TotalMinutes:00}:{remaining.Seconds:00}",reviewBadge);
            }
            if (state == PodState.Ready && ReviewButton(new Rect(card.center.x-72,card.y+121,144,43),"Nhận Rồng",true,"button-gold")
                && breeding.TryCollect(index,time))
                ReviewNotice("Đã nhận rồng trưởng thành vào Túi chứa rồng.");
        }

        void CandyLine(Rect box,string asset,string name,int cost,int owned,int offset)
        {
            BreedingIcon(new Rect(box.x+13,box.y+offset,30,26),asset);
            GUI.Label(new Rect(box.x+51,box.y+offset,box.width-217,27),name,reviewLeft);
            GUI.Label(new Rect(box.xMax-152,box.y+offset,139,27),
                Number(cost)+$" / <color=#{(owned >= cost ? "9CEEAC" : "FF696D")}>{Number(owned)}</color>",reviewRich);
        }

        Rect DrawLifeFrame(Page page)
        {
            var box = new Rect(400,44,480,632);
            GUI.DrawTexture(box,breedingArt["LifeFrame"]);
            LifeCaption(new Rect(box.x+101,box.y+43,278,47),"Tầng Sinh Mệnh",headingStyle);
            if (CloseButton(new Rect(box.xMax-51,box.y+28,42,42)))
                breeding.Show(page == Page.Life ? Page.Incubate : Page.Life);
            return box;
        }

        void LifeCaption(Rect rect,string caption,GUIStyle style)
        {
            var old = GUI.color;
            // One dark offset under crisp localized type, especially over the illuminated hero.
            GUI.color = new Color(.13f,.06f,.05f,old.a);
            GUI.Label(new Rect(rect.x+1,rect.y+1.5f,rect.width,rect.height),caption,style);
            GUI.color = old;
            GUI.Label(rect,caption,style);
        }

        void DrawLifeTier(Rect body)
        {
            Rect artwork = DrawLifeBackdrop(body,246);
            DrawLifeCore(artwork,new Vector2(body.center.x,body.y+120));
            LifeCaption(new Rect(body.x,body.y+2,body.width,41),"Cấp 70",reviewBig);
            Rect bar = new Rect(body.center.x-119,body.y+214,238,21);
            DrawLifeProgress(bar,22_230,30_800);

            Rect stats = new Rect(body.x,body.y+249,body.width,91);
            GUI.DrawTexture(stats,breedingArt["LifeInset"]);
            LifeCaption(new Rect(stats.x,stats.y+1,stats.width,28),"Thuộc tính",lifeHeading);
            if (LifeInfo(new Rect(stats.x+10,stats.y+7,24,24)))
                ReviewNotice("Mức giảm bằng thuộc tính cấp cộng thưởng Đột phá.");
            LifeRow(stats,"Hourglass","Giảm thời gian yêu cầu",breeding.TimeBonus,32);
            LifeRow(stats,"BonBon","Giảm kẹo yêu cầu",breeding.CandyBonus,59);
            var advance = new Rect(stats.xMax-49,stats.y+31,42,42);
            BreedingIcon(advance,"LifeArrow");
            if (GUI.Button(advance,new GUIContent("", "Đột phá"),GUIStyle.none))
                breeding.Show(Page.Breakthrough);

            Rect potions = new Rect(body.x,body.y+346,body.width,160);
            GUI.DrawTexture(potions,breedingArt["LifeInset"]);
            LifeCaption(new Rect(potions.x,potions.y+1,potions.width,29),"Thăng cấp thuộc tính",lifeHeading);
            if (LifeInfo(new Rect(potions.x+10,potions.y+7,24,24)))
                ReviewNotice("Dùng Thuốc Tiên để tăng cấp Tầng Sinh Mệnh.");
            for (int i = 0; i < MedicineArt.Length; i++)
            {
                var card = new Rect(potions.x+18+i*106,potions.y+31,96,78);
                bool selected = breeding.ActiveMedicine == i;
                ColorUtility.TryParseHtmlString("#"+MedicineColors[i],out Color rarity);
                Fill(card,selected ? new Color(1f,.84f,.44f) : Color.Lerp(Color.black,rarity,.58f),0,7);
                Fill(new Rect(card.x+2,card.y+2,card.width-4,card.height-4),
                    Color.Lerp(new Color(.025f,.075f,.10f),rarity,.14f),0,6);
                BreedingIcon(At(new Vector2(card.center.x,card.y+43),64),MedicineArt[i]);
                GUI.Label(new Rect(card.x+2,card.y,card.width-4,18),
                    $"<color=#{MedicineColors[i]}>{BreedingReview.Medicines[i]}</color>",lifeRarity);
                LifeCaption(new Rect(card.x,card.y+57,card.width,21),BreedingReview.MedicineAmounts[i].ToString(),reviewBadge);
                if (ReviewHit(card,true)) breeding.ActiveMedicine = i;
            }
            if (ReviewButton(new Rect(potions.center.x-85,potions.y+111,170,47),"Nâng cấp",true,"button-gold"))
                ReviewNotice("Điểm XP mỗi lọ thuốc tiên chờ bảng cân bằng.");
        }

        void DrawLifeBreakthrough(Rect body)
        {
            Rect artwork = DrawLifeBackdrop(body,246);
            DrawLifeCore(artwork,new Vector2(body.center.x,body.y+149));
            GUI.Label(new Rect(body.x,body.y+4,body.width,42),
                "Đột phá "+BreedingReview.Breakthroughs[breeding.Rank-1],reviewBig);
            int inspected = breeding.InspectedBreakthrough;
            for (int i = 0; i < BreedingReview.Breakthroughs.Length; i++)
            {
                var star = new Rect(body.center.x-126+i*32,body.y+50,29,29);
                if (i == inspected) Circle(new Rect(star.x-2,star.y-2,33,33),new Color(.49f,.23f,.56f,.87f));
                DrawBreedingStar(star,i < breeding.Rank ? StarColors[4] : new Color(.50f,.55f,.64f));
                if (ReviewHit(star,true)) breeding.InspectedBreakthrough = i;
            }
            int viewedRank = inspected+1;
            Rect stats = new Rect(body.x,body.y+249,body.width,91);
            GUI.DrawTexture(stats,breedingArt["LifeInset"]);
            GUI.Label(new Rect(stats.x+5,stats.y+3,stats.width-10,25),"<color=#FFE2A0>Thưởng Đột phá "+BreedingReview.Breakthroughs[inspected]+"</color>",reviewRich);
            string benefit = "Giảm <color=#9CEEAC>"+BreedingReview.Bonuses[inspected]+"%</color> "+
                (inspected%2 == 0 ? "thời gian ấp" : "Kẹo Bòn Bon");
            if (viewedRank == 2 || viewedRank == 3) benefit += "\nMở khóa lồng "+viewedRank;
            GUI.Label(new Rect(stats.x+8,stats.y+25,stats.width-16,49),benefit,reviewRich);

            Rect costs = new Rect(body.x,body.y+346,body.width,160);
            GUI.DrawTexture(costs,breedingArt["LifeInset"]);
            GUI.Label(new Rect(costs.x,costs.y+1,costs.width,27),"<color=#FFE2A0>Yêu cầu Đột phá</color>",reviewRich);
            if (viewedRank <= breeding.Rank)
                GUI.Label(new Rect(costs.x,costs.y+42,costs.width,52),"Đã đạt mốc này.",reviewCenter);
            else if (BreedingReview.TryBreakthroughCost(viewedRank,out int potions,out int shards))
            {
                Rect left = new Rect(costs.x+11,costs.y+30,(costs.width-30)/2,75);
                Rect right = new Rect(left.xMax+8,left.y,left.width,left.height);
                DrawLifeCost(left,"MedicineGold","Lọ thuốc vàng",breeding.GoldMedicine,potions);
                DrawLifeCost(right,"LifeShard","Tinh thể đỏ",breeding.RedShards,shards);
                if (viewedRank == 3)
                    GUI.Label(new Rect(costs.x+12,costs.y+113,105,34),"Chi phí mẫu",reviewMuted);
                if (ReviewButton(new Rect(costs.center.x-79,costs.y+108,158,50),"Đột phá",viewedRank == breeding.Rank+1,"button-gold"))
                {
                    if (breeding.TryBreakthrough()) ReviewNotice("Đã mở lồng ấp thứ "+breeding.Rank+".");
                    else ReviewNotice("Không đủ nguyên liệu đột phá.",true);
                }
            }
            else GUI.Label(new Rect(costs.x,costs.y+42,costs.width,52),"Yêu cầu mốc này chờ xác minh.",reviewCenter);
        }

        Rect DrawLifeBackdrop(Rect body,float artHeight)
        {
            var artwork = new Rect(body.x,body.y,body.width,artHeight);
            GUI.DrawTexture(artwork,breedingArt["LifeCavern"],ScaleMode.StretchToFill);
            return artwork;
        }

        void DrawLifeProgress(Rect bar,int value,int total)
        {
            Fill(bar,new Color(.87f,.61f,.32f),0,10);
            Rect track = new Rect(bar.x+2,bar.y+2,bar.width-4,bar.height-4);
            Fill(track,new Color(.24f,.14f,.09f),0,8);
            float filled = track.width*value/total;
            Fill(new Rect(track.x,track.y,filled,track.height),new Color(.09f,.55f,.78f),0,8);
            Fill(new Rect(track.x+4,track.y+2,filled-8,4),new Color(.55f,.94f,1f,.75f),0,2);
            LifeCaption(bar,Number(value)+" / "+Number(total),reviewBadge);
        }

        void DrawLifeCost(Rect area,string icon,string label,int owned,int cost)
        {
            Recess(area,false);
            BreedingIcon(new Rect(area.x+8,area.y+11,44,49),icon);
            GUI.Label(new Rect(area.x+56,area.y+10,area.width-63,25),label,reviewLeft);
            GUI.Label(new Rect(area.x+55,area.y+36,area.width-62,26),
                $"<color=#{(owned >= cost ? "9CEEAC" : "FF696D")}>{Number(owned)}</color> / "+Number(cost),reviewRich);
        }

        void LifeRow(Rect area,string icon,string label,int bonus,int y)
        {
            BreedingIcon(new Rect(area.x+35,area.y+y+1,25,24),icon);
            GUI.Label(new Rect(area.x+65,area.y+y,area.width-248,26),label,lifeText);
            GUI.Label(new Rect(area.xMax-190,area.y+y,134,26),
                $"<color=#FFE088>10,5%</color> <color=#9CEEAC>+({bonus}%)</color>",lifeValue);
        }

        bool LifeInfo(Rect area)
        {
            Circle(area,new Color(.37f,.88f,1f));
            Circle(new Rect(area.x+2,area.y+2,area.width-4,area.height-4),new Color(.05f,.33f,.46f));
            GUI.Label(area,"i",reviewBadge);
            return ReviewHit(area,true);
        }

        void DrawLifeCore(Rect artwork,Vector2 at)
        {
            if (Event.current.type != EventType.Repaint) return;
            // The pre-rendered orbits share the same center and fit inside the hero.
            float size = Mathf.Min(246,2*Mathf.Min(at.y-artwork.y,artwork.yMax-at.y));
            DrawEffectAtlas(At(at,size),"LifeCoreLoop",
                Mathf.Repeat(Time.unscaledTime/2.7f,1f),6,288,288,48);
        }

        static Rect At(Vector2 center,float size) => new Rect(center.x-size/2,center.y-size/2,size,size);
        static string PurpleStars(int count) => $"<color=#DCA6FF>{count} sao</color>";

        void BreedingIcon(Rect rect,string key,bool mirrored = false)
        {
            var art = breedingArt[key];
            if (art == null) return;
            if (!mirrored)
            {
                GUI.DrawTexture(rect,art,ScaleMode.ScaleToFit);
                return;
            }

            float scale = Mathf.Min(rect.width/art.width,rect.height/art.height);
            float width = art.width*scale;
            float height = art.height*scale;
            var fitted = new Rect(rect.center.x-width/2,rect.center.y-height/2,width,height);
            GUI.DrawTextureWithTexCoords(fitted,art,new Rect(1,0,-1,1));
        }

        void ReviewGlow(Vector2 point,float size,Color hue,float alpha)
        {
            if (alpha <= 0) return;
            Color previous = GUI.color;
            hue.a = alpha;
            GUI.color = hue;
            IconEffect(new Rect(point.x-size*.5f,point.y-size*.5f,size,size),"burst-glow");
            GUI.color = previous;
        }

        void ReviewSpark(Vector2 point,float size,Color hue,float alpha)
        {
            Color previous = GUI.color;
            hue.a = alpha;
            GUI.color = hue;
            IconEffect(new Rect(point.x-size*.5f,point.y-size*.5f,size,size),"burst-spark");
            GUI.color = previous;
        }

        bool ReviewButton(Rect rect,string caption,bool enabled = true,string art = null)
        {
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            bool clicked = Button(rect,caption,well,buttonArt: art);
            GUI.enabled = previous;
            return clicked;
        }

        static bool ReviewHit(Rect rect,bool enabled)
        {
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            bool clicked = GUI.Button(rect,GUIContent.none,GUIStyle.none);
            GUI.enabled = previous;
            return clicked;
        }

#if UNITY_EDITOR
        public void RefillBreedingReviewMaterials()
        {
            breeding.RefillReviewMaterials();
            ReviewNotice("Đã nạp Huyền Tinh và nguyên liệu Đột phá mẫu.");
        }
#endif

        void ReviewNotice(string message,bool error = false)
        {
            reviewNotice = message;
            reviewError = error;
            reviewNoticeUntil = Time.unscaledTime+3.2f;
        }
    }
}
