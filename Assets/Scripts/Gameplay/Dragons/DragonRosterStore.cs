using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Xml;

namespace DragonIslandReborn
{
    internal sealed class DragonRosterStore
    {
        readonly string primary;
        readonly string backup;
        readonly string gate;
        readonly Func<string> readConstructionV1;

        internal DragonRosterStore(string directory, Func<string> readConstructionV1 = null)
        {
            primary = Path.Combine(directory, "dragon-roster.json");
            backup = primary + ".bak";
            gate = primary + ".lock";
            this.readConstructionV1 = readConstructionV1;
        }

        internal RosterSave Read()
        {
            using (LockProfile()) return ReadOrInitialize();
        }

        internal RosterResult Change(long revision, Func<RosterSave, RosterResult> command)
        {
            try
            {
                using (LockProfile())
                {
                    RosterSave state = ReadOrInitialize();
                    if (state.Revision != revision) return RosterResult.StaleRevision;
                    if (state.Revision == long.MaxValue) return RosterResult.SaveUnavailable;
                    RosterResult result = command(state);
                    if (result != RosterResult.Applied) return result;
                    state.Revision++;
                    Write(state);
                    return RosterResult.Applied;
                }
            }
            catch (Exception error) when (IsStorageFailure(error))
            {
                return RosterResult.SaveUnavailable;
            }
        }

        // Explicitly inspect a backup for recovery. A corrupt or unknown primary never authorizes writes.
        internal RosterSnapshot ReadRecoverySnapshot()
        {
            using (LockProfile()) return new RosterSnapshot(ReadSave(backup));
        }

        FileStream LockProfile()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(primary));
            return new FileStream(gate, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        RosterSave ReadOrInitialize()
        {
            try
            {
                return ReadSave(primary);
            }
            catch (FileNotFoundException) when (!File.Exists(backup))
            {
                string legacy = readConstructionV1?.Invoke();
                if (legacy != null) ConstructionV1Archive.Validate(legacy);
                var state = new RosterSave { ConstructionV1Archive = legacy };
                Write(state, initialize: true);
                return ReadSave(primary);
            }
        }

        static RosterSave ReadSave(string path)
        {
            using var stream = File.OpenRead(path);
            var save = (RosterSave)new DataContractJsonSerializer(typeof(RosterSave)).ReadObject(stream);
            if (save?.Version == 1)
                save.Food = new FoodBoatSave();
            if (save?.Version == 1 || save?.Version == 2)
                save.LifeTower = new LifeTowerSave();
            if (save != null && save.Version >= 1 && save.Version <= 3)
            {
                save.Breeding = new BreedingSave();
                save.Version = RosterSave.CurrentVersion;
            }
            if (save == null || !save.IsValid()) throw new InvalidDataException("Invalid or unsupported roster save.");
            return save;
        }

        void Write(RosterSave state, bool initialize = false)
        {
            if (!state.IsValid()) throw new InvalidDataException("Invalid roster state.");
            string staged = primary + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(staged, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    new DataContractJsonSerializer(typeof(RosterSave)).WriteObject(stream, state);
                    stream.Flush(true);
                }

                ReadSave(staged);
                if (initialize) File.Move(staged, primary);
                else File.Replace(staged, primary, backup);
            }
            finally
            {
                try { File.Delete(staged); }
                catch (Exception error) when (IsStorageFailure(error)) { /* An abandoned temp file is never loaded. */ }
            }
        }

        static bool IsStorageFailure(Exception error) => error is IOException || error is UnauthorizedAccessException
            || error is InvalidDataException || error is SerializationException || error is XmlException
            || error is NotSupportedException;
    }
}
