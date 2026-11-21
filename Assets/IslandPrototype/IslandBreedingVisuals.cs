using UnityEngine;

namespace DragonIslandReborn
{
    public sealed partial class IslandConstruction
    {
        static readonly Rect EggTrigger = new Rect(475,88,72,89);
        static readonly Rect EggNestBounds = new Rect(463,87,94,90);
        const int FxPadding = 2;

        Texture2D LevelEgg(int level) => eggLevels[level-1] ?? breedingArt["Egg"];

        void DrawLevelEgg(Rect bounds,int level)
        {
            Texture2D egg = LevelEgg(level);
            if (egg != null) GUI.DrawTexture(bounds,egg,ScaleMode.ScaleToFit);
        }

        void DrawIslandEgg(bool hasIsland)
        {
            if (!hasIsland || Event.current.type != EventType.Repaint) return;
            Texture2D nest = breedingArt["EggNestClean"];
            Texture2D egg = LevelEgg(breeding.Level);
            if (nest == null || egg == null) return;
            if (environment == null || !environment.DrawsEggNest)
                GUI.DrawTexture(EggNestBounds,nest,ScaleMode.StretchToFill);

            float phase = Mathf.Repeat(Time.unscaledTime/3.2f,1f)*Mathf.PI*2;
            float lift = Mathf.Sin(phase);
            const float height = 74f;
            float width = height*egg.width/egg.height;
            var shell = new Rect(511f-width*.5f,129f-height*.5f-5f*lift,width,height);

            Color previous = GUI.color;
            Color world = environment?.WorldTint ?? Color.white;
            GUI.color = previous*Color.Lerp(world,Color.white,.72f);
            GUI.DrawTexture(shell,egg,ScaleMode.StretchToFill);
            // The level-specific mask lies inside the shell. Both passes share one pivot and rect.
            GUI.color = previous*new Color(1f,1f,1f,.48f+.25f*lift);
            DrawAtlasFrame(shell,"EggEmission",breeding.Level-1,4,132,160);
            GUI.color = previous;
        }

        const int CastFrames = 48;

        void DrawCastingThreads(Rect chamber,float progress,bool front)
        {
            if (Event.current.type != EventType.Repaint) return;
            float width = chamber.width*.5f;
            int bank = front ? CastFrames : 0;
            // A short stagger keeps the two passes readable. Both arrive before the result.
            for (int side = 0; side < 2; side++)
            {
                float delay = side*.085f;
                float t = Mathf.Clamp01((progress-delay)/(1f-delay));
                int frame = Mathf.Min(Mathf.FloorToInt(t*CastFrames),CastFrames-1);
                Rect half = new Rect(chamber.x+side*width,chamber.y,width,chamber.height);
                DrawAtlasFrame(half,"BreedingCast",bank+frame,8,253,176,side == 1);
            }
        }

        void DrawEffectAtlas(Rect rect,string key,float progress,int columns,int width,int height,int count)
        {
            int frame = Mathf.Clamp(Mathf.FloorToInt(progress*count),0,count-1);
            DrawAtlasFrame(rect,key,frame,columns,width,height);
        }

        void DrawAtlasFrame(Rect rect,string key,int frame,int columns,int width,int height,bool mirror = false)
        {
            Texture2D texture = breedingArt[key];
            if (texture == null) return;
            int x = (frame%columns)*(width+2*FxPadding)+FxPadding;
            int y = (frame/columns)*(height+2*FxPadding)+FxPadding;
            var uv = new Rect(
                (x+.5f)/texture.width,1-(y+height-.5f)/texture.height,
                (width-1f)/texture.width,(height-1f)/texture.height);
            if (mirror) uv = new Rect(uv.xMax,uv.y,-uv.width,uv.height);
            GUI.DrawTextureWithTexCoords(rect,texture,uv);
        }
    }
}
