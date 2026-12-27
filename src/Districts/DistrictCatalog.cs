using System;
using System.Collections.Generic;
using ApexCommon;

namespace ApexPatrol.Districts
{
    internal sealed class DistrictCatalog
    {
        private readonly Dictionary<string, DistrictProfile> zones =
            new Dictionary<string, DistrictProfile>(StringComparer.OrdinalIgnoreCase);
        internal static readonly DistrictProfile Unknown =
            new DistrictProfile("Unassigned", PatrolAgency.None, 0, 0, 0, 0);

        internal DistrictCatalog()
        {
            var ini = IniHelper.OpenOrCreate("Plugins/LSPDFR/ApexPatrol/ApexPatrol.ini");
            // Zone labels are GET_NAME_OF_ZONE results, not popzone IPL identifiers.
            // These are ApexPatrol gameplay groupings, not LSPDFR agency boundaries.
            Add("Downtown", PatrolAgency.LSPD, 3, 65, 75, 45,
                "DOWNT ALTA PILLBOX TEXTI MURRI LMESA STRAW");
            Add("SouthLosSantos", PatrolAgency.LSPD, 4, 85, 55, 40,
                "DAVIS CHAMH RANCHO BANNING CYPRE ELYSIAN EBURO AIRP DELSOL LOSPUER");
            Add("Vinewood", PatrolAgency.LSPD, 3, 50, 65, 55,
                "DTVINE EAST_V WVINE VINE CHIL HAWICK BURTON ROCKF RICHM GOLF");
            Add("WestLosSantos", PatrolAgency.LSPD, 2, 40, 60, 65,
                "BEACH DELBE DELPE MORN MOVIE KOREAT PBLUFF");
            Add("SandyShores", PatrolAgency.LSSD, 3, 65, 65, 50,
                "SANDY ALAMO DESRT HARMO SLAB ZQ_UAR");
            Add("Grapeseed", PatrolAgency.LSSD, 2, 35, 45, 65,
                "GRAPES GALFISH SANCHIA ELGORL");
            Add("PaletoBay", PatrolAgency.LSSD, 2, 35, 50, 70,
                "PALETO PALFOR PROCOB MTCHIL BRADP BRADT");
            Add("RuralCounty", PatrolAgency.LSSD, 2, 40, 50, 55,
                "GREATC CANNY CCREAK CALAFB CMSW CHU BHAMCA BANHAMC TONGVA TONGVAH");
            
            void Add(string id, PatrolAgency agency, int units, int crime, int traffic, int community, string codes)
            {
                string section = "District." + id;
                var profile = new DistrictProfile(id, agency,
                    ini.ReadInt32(section, "TargetUnits", units),
                    ini.ReadInt32(section, "CrimeWeight", crime),
                    ini.ReadInt32(section, "TrafficWeight", traffic),
                    ini.ReadInt32(section, "CommunityWeight", community));
                foreach (string code in codes.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    zones.Add(code, profile);
            }
        }

        internal DistrictProfile Resolve(string zone)
        {
            DistrictProfile profile;
            return !string.IsNullOrWhiteSpace(zone) && zones.TryGetValue(zone.Trim(), out profile)
                ? profile : Unknown;
        }
    }
}
