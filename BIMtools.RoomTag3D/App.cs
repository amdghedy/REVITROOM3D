using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.UI;

namespace BIMtools.RoomTag3D
{
    public class App : IExternalApplication
    {
        private const string TabName = "BIM TOOLS";
        private const string PanelName = "3D";

        public Result OnStartup(UIControlledApplication application)
        {
            Result result = Result.Succeeded;

            try
            {
                // 1. Create the custom Ribbon Tab if it doesn't exist
                try
                {
                    application.CreateRibbonTab(TabName);
                }
                catch (Autodesk.Revit.Exceptions.ArgumentException)
                {
                    // Tab already exists - this is fine
                }

                // 2. Get or create the "3D" panel under "BIM TOOLS"
                RibbonPanel panel = null;

                // Get all panels in BIM TOOLS tab
                List<RibbonPanel> panels = application.GetRibbonPanels(TabName);

                // Look for existing "3D" panel
                foreach (RibbonPanel existingPanel in panels)
                {
                    if (existingPanel.Name.Equals(PanelName))
                    {
                        panel = existingPanel;
                        break;
                    }
                }

                // Create panel if it doesn't exist
                if (panel == null)
                {
                    panel = application.CreateRibbonPanel(TabName, PanelName);
                }

                // 3. Create the push button
                string assemblyPath = System.Reflection.Assembly.GetExecutingAssembly().Location;

                PushButtonData buttonData = new PushButtonData(
                    "cmd_3DRoom",        // Internal button identifier
                    "3D room",           // Text displayed on the button
                    assemblyPath,        // Path to this .dll
                    "BIMtools.RoomTag3D.Cmd_3dRoomTag" // Full class name
                );

                // Add tooltip
                buttonData.ToolTip = "Creates a 3D generic model tag at the centroid of each room in the current view.";
                buttonData.LongDescription = "This tool reads room names from rooms in the current view and creates 3D text representations for visualization in 3D views.";

                // 4. Add the button to the panel
                PushButton pushButton = panel.AddItem(buttonData) as PushButton;

                // Optional: Set availability (button always enabled)
                pushButton.Enabled = true;

                // REMOVED: TaskDialog.Show("Add-in Loaded", ...);
                // The add-in now loads silently without showing a message
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Add-in Error", $"Failed to initialize add-in:\n{ex.Message}");
                result = Result.Failed;
            }

            return result;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }
    }
}