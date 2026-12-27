using ApexPatrol.Configuration;

namespace ApexPatrol.Traffic
{
    internal sealed partial class TrafficStopController
    {
        private readonly ModelCatalog catalog;
        private string selectedDriverModel = DriverModel;
        private string selectedCarModel = CarModel;
        private int selectedPlateStyle = -1;

        private void SelectEncounterModels()
        {
            var returning = records.OfferReturningBolo(unit.District.Id, random);
            boloReturn = returning != null;
            // Do not change the identity of an unavailable returning vehicle or ped.
            if (boloReturn && (!ModelCatalog.Available(returning.VehicleModel, true) ||
                !ModelCatalog.Available(returning.PedModel, false))) boloReturn = false;
            recordPlate = boloReturn ? returning.Plate : options.EnablePersistentRecords ? records.NewPlate() : "";
            selectedCarModel = boloReturn ? returning.VehicleModel : catalog.CivilianCar(random, CarModel);
            selectedDriverModel = boloReturn ? returning.PedModel : catalog.CivilianPed(random, DriverModel);
            selectedPlateStyle = boloReturn ? returning.PlateStyle : catalog.PlateStyle(random);
        }
    }
}
