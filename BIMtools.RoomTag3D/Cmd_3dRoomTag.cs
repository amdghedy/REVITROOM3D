using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BIMtools.RoomTag3D
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class Cmd_3dRoomTag : IExternalCommand
    {
        // The Family name and parameter name must match your family exactly.
        private const string _familyName = "3D_Room_Tag_1m";
        private const string _familyParameterName = "RoomName";

        public Result Execute(
          ExternalCommandData commandData,
          ref string message,
          ElementSet elements)
        {
            // 1. Get access to the current Revit document and application.
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Application app = uiapp.Application;
            Document doc = uidoc.Document;

            // 2. Get all rooms in the CURRENT VIEW.
            FilteredElementCollector collector = new FilteredElementCollector(doc, doc.ActiveView.Id);
            ICollection<Element> roomCollection = collector.OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().ToElements();

            if (roomCollection.Count == 0)
            {
                TaskDialog.Show("No Rooms", "No rooms found in the current view.");
                return Result.Cancelled;
            }

            // 3. Find the required family symbol in the document. If not found, load it.
            FamilySymbol familySymbol = FindOrLoadFamilySymbol(doc, app, _familyName);
            if (familySymbol == null)
            {
                message = $"Could not find or load the required family: '{_familyName}'. Please ensure it exists.";
                return Result.Failed;
            }

            // 4. Start a transaction to modify the document.
            using (Transaction tx = new Transaction(doc))
            {
                tx.Start("Create 3D Room Tags");

                int placedCount = 0;
                int skippedCount = 0;

                foreach (Element elem in roomCollection)
                {
                    Room room = elem as Room;
                    if (room == null) continue; // Skip if not a Room element.

                    // Get the room's location point (its centroid/insertion point).
                    LocationPoint roomLoc = room.Location as LocationPoint;
                    if (roomLoc == null)
                    {
                        skippedCount++; // Skip unplaced rooms.
                        continue;
                    }

                    XYZ insertionPoint = roomLoc.Point;

                    // 5. Create a family instance at the room's location.
                    FamilyInstance instance = doc.Create.NewFamilyInstance(
                        insertionPoint,
                        familySymbol,
                        StructuralType.NonStructural);

                    if (instance != null)
                    {
                        placedCount++;
                        // 6. Set the 'RoomName' parameter of the instance to the room's name.
                        Parameter tagParam = instance.LookupParameter(_familyParameterName);
                        if (tagParam != null && tagParam.IsReadOnly == false)
                        {
                            string roomName = room.Name;
                            tagParam.Set(roomName);
                        }
                    }
                }

                tx.Commit(); // Save all changes to the document.

                // 7. Report results to the user.
                TaskDialog.Show("Complete",
                    $"Operation Complete.\n" +
                    $"Rooms Processed: {roomCollection.Count}\n" +
                    $"3D Tags Placed: {placedCount}\n" +
                    $"Rooms Skipped (no location): {skippedCount}");
            }

            return Result.Succeeded;
        }

        /// <summary>
        /// Finds a loaded FamilySymbol by name, or attempts to load it from a default directory.
        /// </summary>
        private FamilySymbol FindOrLoadFamilySymbol(Document doc, Application app, string familyName)
        {
            // First, try to find an already loaded symbol of this family.
            FilteredElementCollector collector = new FilteredElementCollector(doc);
            collector.OfClass(typeof(FamilySymbol));

            // CORRECTED: Cast<FamilySymbol> not CasteFamilySymbol
            var targetSymbol = collector.Cast<FamilySymbol>()
                .FirstOrDefault(sym => sym.Family.Name.Equals(familyName, StringComparison.OrdinalIgnoreCase));

            if (targetSymbol != null)
            {
                // Ensure the symbol is active (can be used to create instances).
                if (!targetSymbol.IsActive)
                    targetSymbol.Activate();
                return targetSymbol;
            }

            // If not found, try to load the family from a file.
            // YOU MUST UPDATE THIS PATH to where you saved your .rfa file.
            string defaultFamilyPath = @"C:\Users\abdelrehem.mohamed\Desktop\3D_Room_Tag_1m.rfa";

            try
            {
                Family loadedFamily = null;
                if (doc.LoadFamily(defaultFamilyPath, new FamilyLoadOptions(), out loadedFamily))
                {
                    // Get the first available symbol from the newly loaded family.
                    var symbolId = loadedFamily.GetFamilySymbolIds().FirstOrDefault();
                    if (symbolId != null)
                    {
                        targetSymbol = doc.GetElement(symbolId) as FamilySymbol;
                        if (targetSymbol != null && !targetSymbol.IsActive)
                            targetSymbol.Activate();
                        return targetSymbol;
                    }
                }
            }
            catch
            {
                // Silent catch - we will return null and show a message in the main method.
            }
            return null; // Family could not be found or loaded.
        }
    }

    /// <summary>
    /// A basic class to handle family loading options.
    /// </summary>
    public class FamilyLoadOptions : IFamilyLoadOptions
    {
        public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
        {
            overwriteParameterValues = false;
            return false; // Do NOT load a duplicate.
        }

        public bool OnSharedFamilyFound(Family sharedFamily, bool familyInUse, out FamilySource source, out bool overwriteParameterValues)
        {
            source = FamilySource.Family;
            overwriteParameterValues = false;
            return true;
        }
    }
}