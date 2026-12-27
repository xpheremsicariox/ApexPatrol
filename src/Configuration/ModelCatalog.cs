using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using Rage;
using Rage.Native;

namespace ApexPatrol.Configuration
{
    [DataContract]
    internal sealed class ModelEntry
    {
        [DataMember(Name="model")] public string Model;
        [DataMember(Name="agency")] public string Agency;
        [DataMember(Name="enabled")] public bool Enabled;
        [DataMember(Name="spawnWeight")] public int Weight;
    }

    [DataContract]
    internal sealed class PlateEntry
    {
        [DataMember(Name="index")] public int Index;
        [DataMember(Name="enabled")] public bool Enabled;
        [DataMember(Name="spawnWeight")] public int Weight;
    }

    internal sealed class ModelCatalog
    {
        private readonly ModelEntry[] civilianPeds = Read<ModelEntry>("Peds", "Civilian.json");
        private readonly ModelEntry[] civilianCars = Read<ModelEntry>("Vehicles", "Civilian.json");
        private readonly ModelEntry[] policePeds = Read<ModelEntry>("Peds", "Police.json");
        private readonly ModelEntry[] policeCars = Read<ModelEntry>("Vehicles", "Police.json");
        private readonly PlateEntry[] plates = Read<PlateEntry>("Vehicles", "Plates.json");

        private static T[] Read<T>(string folder, string name)
        {
            string path = Path.Combine("Plugins", "LSPDFR", "ApexPatrol", folder, name);
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length > 524288)
                    throw new InvalidDataException("Missing or oversized catalog.");
                using (var stream = File.OpenRead(path))
                {
                    var rows = (T[])new DataContractJsonSerializer(typeof(T[])).ReadObject(stream);
                    if (rows == null || rows.Length > 2500) throw new InvalidDataException("Invalid catalog size.");
                    return rows;
                }
            }
            catch (ThreadAbortException) { throw; }
            catch (Exception ex)
            {
                Game.LogTrivial("[ApexPatrol] " + folder + "/" + name + ": " + ex.Message + "; using defaults.");
                return new T[0];
            }
        }

        internal static bool ValidName(string model)
        {
            return !string.IsNullOrEmpty(model) && model.Length <= 64 &&
                model.All(c => c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '_');
        }

        internal static bool Available(string model, bool vehicle)
        {
            if (!ValidName(model) || (!vehicle && model.StartsWith("a_c_", StringComparison.OrdinalIgnoreCase))) return false;
            uint hash = NativeFunction.Natives.GET_HASH_KEY<uint>(model);
            return NativeFunction.Natives.IS_MODEL_IN_CDIMAGE<bool>(hash) &&
                (vehicle ? NativeFunction.Natives.IS_MODEL_A_VEHICLE<bool>(hash) &&
                    NativeFunction.Natives.IS_THIS_MODEL_A_CAR<bool>(hash) :
                    NativeFunction.Natives.IS_MODEL_A_PED<bool>(hash));
        }

        private static string Pick(ModelEntry[] rows, string agency, bool vehicle, string fallback, Random random)
        {
            // Validate only a bounded number of selected candidates; never stream a whole catalog.
            var candidates = rows.Where(x => x != null && x.Enabled && x.Weight > 0 && ValidName(x.Model) &&
                (agency == null || string.Equals(x.Agency, agency, StringComparison.OrdinalIgnoreCase)))
                .GroupBy(x => x.Model, StringComparer.OrdinalIgnoreCase).Select(x => x.First()).ToList();
            for (int i = 0; i < 12 && candidates.Count > 0; i++)
            {
                int total = candidates.Sum(x => Math.Min(1000, x.Weight));
                int draw = random.Next(total);
                ModelEntry chosen = candidates[0];
                foreach (var row in candidates)
                {
                    draw -= Math.Min(1000, row.Weight);
                    if (draw < 0) { chosen = row; break; }
                }
                candidates.Remove(chosen);
                if (Available(chosen.Model, vehicle)) return chosen.Model;
            }
            return fallback;
        }

        internal string CivilianPed(Random random, string fallback) => Pick(civilianPeds, null, false, fallback, random);
        internal string CivilianCar(Random random, string fallback) => Pick(civilianCars, null, true, fallback, random);
        internal string PolicePed(string agency, Random random, string fallback) => Pick(policePeds, agency, false, fallback, random);
        internal string PoliceCar(string agency, Random random, string fallback) => Pick(policeCars, agency, true, fallback, random);

        internal int PlateStyle(Random random)
        {
            var rows = plates.Where(x => x != null && x.Enabled && x.Index >= 0 && x.Index <= 12 && x.Weight > 0)
                .GroupBy(x => x.Index).Select(x => x.First()).ToArray();
            if (rows.Length == 0) return -1;
            int draw = random.Next(rows.Sum(x => Math.Min(1000, x.Weight)));
            foreach (var row in rows)
            {
                draw -= Math.Min(1000, row.Weight);
                if (draw < 0) return row.Index;
            }
            return -1;
        }

        internal static void ApplyPlateStyle(Vehicle car, int index)
        {
            if (index < 0 || index > 12) return;
            // Limit to styles supported by the installed game. Default texture is retained on failure.
            try
            {
                int count = NativeFunction.Natives.GET_NUMBER_OF_VEHICLE_NUMBER_PLATES<int>();
                if (index < count) NativeFunction.Natives.SET_VEHICLE_NUMBER_PLATE_TEXT_INDEX(car, index);
            }
            catch (ThreadAbortException) { throw; }
            catch (Exception ex) { Game.LogTrivial("[ApexPatrol] Plate style skipped: " + ex.Message); }
        }
    }
}
