using System;

namespace ApexPatrol.Records
{
    internal sealed class PatrolRecord
    {
        internal Guid Id;
        internal DateTime TimeUtc;
        internal string Kind, District, Plate, Outcome, Detail;
        internal DateTime BoloExpiresUtc;
        internal string VehicleModel, PedModel;
        internal int PlateStyle;
    }
}
