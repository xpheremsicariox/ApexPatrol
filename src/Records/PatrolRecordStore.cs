using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using ApexPatrol.Configuration;
using Rage;

namespace ApexPatrol.Records
{
    // Session-owned bounded history. No game entity handles are persisted.
    internal sealed class PatrolRecordStore
    {
        private const string Header = "APEXPATROL-RECORDS-2";
        private const string LegacyHeader = "APEXPATROL-RECORDS-1";
        private const int MaxBytes = 1024 * 1024;
        private readonly PatrolSettings options;
        private readonly string path = Path.Combine("Plugins", "LSPDFR", "ApexPatrol", "Records", "Encounters.tsv");
        private readonly List<PatrolRecord> history = new List<PatrolRecord>();
        private readonly HashSet<string> offered = new HashSet<string>(StringComparer.Ordinal);
        private bool dirty, closed, readOnly;
        private long nextSave;

        internal PatrolRecordStore(PatrolSettings options)
        {
            this.options = options;
            if (options.EnablePersistentRecords) Load();
        }

        internal int Count { get { return history.Count; } }
        internal int ActiveBoloCount { get { return OpenBolos(DateTime.UtcNow).Count(); } }

        internal string NewPlate()
        {
            for (int i = 0; i < 8; i++)
            {
                string candidate = "AP" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
                if (!history.Any(x => x.Plate == candidate)) return candidate;
            }
            return "";
        }

        internal PatrolRecord OfferReturningBolo(string district, Random random)
        {
            if (closed || !options.EnablePersistentRecords || !options.EnableCivilianBehavior ||
                random.Next(100) >= options.BoloReturnChance) return null;
            DateTime now = DateTime.UtcNow;
            var candidates = OpenBolos(now).Where(x => x.District == district &&
                !offered.Contains(x.Plate) && x.TimeUtc <= now.AddMinutes(-3)).ToArray();
            if (candidates.Length == 0) return null;
            var selected = candidates[random.Next(candidates.Length)];
            offered.Add(selected.Plate);
            return selected;
        }

        internal void Record(string kind, string district, string plate, string outcome,
            string detail, bool escaped = false, bool resolved = false,
            string vehicleModel = "", string pedModel = "", int plateStyle = -1)
        {
            if (closed || !options.EnablePersistentRecords) return;
            DateTime now = DateTime.UtcNow;
            plate = IsPlate(plate) ? plate : "";
            DateTime expiry = DateTime.MinValue;
            if (plate.Length > 0 && !resolved)
            {
                var previous = history.LastOrDefault(x => x.Plate == plate);
                if (previous != null && previous.BoloExpiresUtc > now) expiry = previous.BoloExpiresUtc;
                if (escaped) expiry = now.AddHours(options.BoloLifetimeHours);
            }
            history.Add(new PatrolRecord
            {
                Id = Guid.NewGuid(), TimeUtc = now, Kind = Clean(kind, 40),
                District = Clean(district, 50), Plate = plate, Outcome = Clean(outcome, 40),
                Detail = Clean(detail, 160), BoloExpiresUtc = expiry,
                VehicleModel = ModelCatalog.ValidName(vehicleModel) ? vehicleModel : "",
                PedModel = ModelCatalog.ValidName(pedModel) ? pedModel : "",
                PlateStyle = Math.Max(-1, Math.Min(12, plateStyle))
            });
            Trim();
            dirty = true;
        }

        private IEnumerable<PatrolRecord> OpenBolos(DateTime now)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = history.Count - 1; i >= 0; i--)
            {
                PatrolRecord row = history[i];
                if (row.Plate.Length > 0 && seen.Add(row.Plate) && row.BoloExpiresUtc > now)
                    yield return row;
            }
        }

        internal string Summary()
        {
            var latest = history.LastOrDefault();
            var bolo = OpenBolos(DateTime.UtcNow).Take(3).Select(x => x.Plate + " / " + x.District);
            return "Records: " + Count + " | Open BOLOs: " + ActiveBoloCount +
                (latest == null ? "" : "\nLatest: " + latest.Kind + " / " + latest.Outcome) +
                (ActiveBoloCount == 0 ? "" : "\nBOLO: " + string.Join(", ", bolo)) +
                (readOnly ? "\nStorage read-only; see log." : "");
        }

        private void Trim()
        {
            int extra = history.Count - options.MaxEncounterRecords;
            if (extra > 0) history.RemoveRange(0, extra);
        }

        private void Load()
        {
            try
            {
                if (!File.Exists(path)) return;
                if (new FileInfo(path).Length > MaxBytes) throw new InvalidDataException("Records exceed size limit.");
                using (var reader = new StreamReader(path, Encoding.UTF8))
                {
                    string header = reader.ReadLine();
                    bool legacy = header == LegacyHeader;
                    if (!legacy && header != Header) throw new InvalidDataException("Unknown records format.");
                    string line;
                    int rows = 0;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (++rows > 2000) throw new InvalidDataException("Too many records.");
                        string[] f = line.Split('\t');
                        Guid id; long timestamp, expiry;
                        if (f.Length != (legacy ? 8 : 11) || !Guid.TryParse(f[0], out id) ||
                            !long.TryParse(f[1], NumberStyles.None, CultureInfo.InvariantCulture, out timestamp) ||
                            !long.TryParse(f[7], NumberStyles.None, CultureInfo.InvariantCulture, out expiry) ||
                            timestamp <= 0 || timestamp > DateTime.MaxValue.Ticks ||
                            expiry < 0 || expiry > DateTime.MaxValue.Ticks ||
                            (f[4].Length != 0 && !IsPlate(f[4])))
                            throw new InvalidDataException("Malformed record.");
                        history.Add(new PatrolRecord { Id = id, TimeUtc = new DateTime(timestamp, DateTimeKind.Utc),
                            Kind = Clean(f[2], 40), District = Clean(f[3], 50), Plate = f[4],
                            Outcome = Clean(f[5], 40), Detail = Clean(f[6], 160),
                            BoloExpiresUtc = new DateTime(expiry, DateTimeKind.Utc),
                            VehicleModel = legacy ? "asea" : Clean(f[8], 64),
                            PedModel = legacy ? "a_m_y_business_01" : Clean(f[9], 64),
                            PlateStyle = legacy ? -1 : ReadPlateStyle(f[10]) });
                    }
                }
                Trim();
            }
            catch (ThreadAbortException) { throw; }
            catch (Exception ex)
            {
                history.Clear();
                readOnly = true;
                Game.LogTrivial("[ApexPatrol] Records not overwritten: " + ex.Message);
            }
        }

        internal void Tick(bool pressure)
        {
            if (closed || pressure || !dirty || readOnly || Stopwatch.GetTimestamp() < nextSave) return;
            Save();
        }

        private void Save()
        {
            if (readOnly || !dirty || !options.EnablePersistentRecords) return;
            nextSave = Stopwatch.GetTimestamp() + 15L * Stopwatch.Frequency;
            string temporary = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var writer = new StreamWriter(temporary, false, new UTF8Encoding(false)))
                {
                    writer.WriteLine(Header);
                    foreach (var row in history)
                        writer.WriteLine(string.Join("\t", row.Id.ToString("D"),
                            row.TimeUtc.Ticks.ToString(CultureInfo.InvariantCulture), row.Kind, row.District,
                            row.Plate, row.Outcome, row.Detail,
                            row.BoloExpiresUtc.Ticks.ToString(CultureInfo.InvariantCulture), row.VehicleModel,
                            row.PedModel, row.PlateStyle.ToString(CultureInfo.InvariantCulture)));
                }
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
                dirty = false;
            }
            catch (ThreadAbortException) { throw; }
            catch (Exception ex) { Game.LogTrivial("[ApexPatrol] Records save failed: " + ex.Message); }
            finally { try { if (File.Exists(temporary)) File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }

        internal void Close()
        {
            if (closed) return;
            closed = true;
            Save();
        }

        private static string Clean(string text, int max)
        {
            text = (text ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
            return text.Length > max ? text.Substring(0, max) : text;
        }

        private static int ReadPlateStyle(string value)
        {
            int style;
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out style) &&
                style >= -1 && style <= 12 ? style : -1;
        }

        private static bool IsPlate(string plate)
        {
            return plate != null && plate.Length == 8 && plate.StartsWith("AP", StringComparison.Ordinal) &&
                plate.Substring(2).All(c => (c >= '0' && c <= '9') || (c >= 'A' && c <= 'F'));
        }
    }
}
