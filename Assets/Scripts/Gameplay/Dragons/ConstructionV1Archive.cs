using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace DragonIslandReborn
{
    // The active wallet and plots stay in Construction.v1. Preserve the exact migration fixture separately.
    [DataContract]
    internal sealed class ConstructionV1Archive
    {
        [DataMember(Name = "gold", IsRequired = true)] public long Gold { get; private set; }
        [DataMember(Name = "diamonds", IsRequired = true)] public long Diamonds { get; private set; }
        [DataMember(Name = "xp", IsRequired = true)] public long Xp { get; private set; }
        [DataMember(Name = "amber", IsRequired = true)] public long Amber { get; private set; }
        [DataMember(Name = "quartz", IsRequired = true)] public long Quartz { get; private set; }
        [DataMember(Name = "plots", IsRequired = true)] public Plot[] Plots { get; private set; }

        [DataContract]
        internal sealed class Plot
        {
            [DataMember(Name = "kind", IsRequired = true)] public int Kind { get; private set; }
            [DataMember(Name = "level", IsRequired = true)] public int Level { get; private set; }
            [DataMember(Name = "stored", IsRequired = true)] public long Stored { get; private set; }
            [DataMember(Name = "since", IsRequired = true)] public long Since { get; private set; }
        }

        internal static void Validate(string json)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            var saved = (ConstructionV1Archive)new DataContractJsonSerializer(
                typeof(ConstructionV1Archive)).ReadObject(stream);
            if (saved == null || saved.Gold < 0 || saved.Diamonds < 0 || saved.Xp < 0 || saved.Amber < 0
                || saved.Quartz < 0 || saved.Plots == null || saved.Plots.Length != 4)
                throw new InvalidDataException("Invalid Construction.v1 wallet or plots.");

            var counts = new int[4];
            foreach (Plot plot in saved.Plots)
            {
                if (plot == null || plot.Stored < 0 || plot.Since < 0 || plot.Kind < -1 || plot.Kind >= counts.Length)
                    throw new InvalidDataException("Invalid Construction.v1 plot.");
                if (plot.Kind == -1 ? plot.Level != 0
                    : plot.Level < 1 || plot.Level > BuildingEconomy.MaxLevel || ++counts[plot.Kind] > 2)
                    throw new InvalidDataException("Invalid Construction.v1 plot level or building count.");
            }
        }
    }
}
