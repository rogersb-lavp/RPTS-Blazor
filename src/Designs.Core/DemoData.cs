namespace Designs.Core;

/// <summary>
/// Invented designs and suppliers so the app can be shown without a database.
/// Part numbers, makers and prices here are made up. Dates are set relative to today so the dashboard always has something to show.
/// </summary>
public static class DemoData
{
    public static List<Supplier> Suppliers() =>
    [
        new()
        {
            Id = 1, Company = "Digi-Key", Kind = "Distributor", Website = "https://www.digikey.com", Notes = "Default for small quantities.",
            Contacts = [new() { Id = 1, Name = "Sales desk", Role = "Order support", Email = "orders@example.com" }],
        },
        new()
        {
            Id = 2, Company = "Mouser", Kind = "Distributor", Website = "https://www.mouser.com", Notes = "Second source for passives.",
            Contacts = [new() { Id = 2, Name = "Dana Whitfield", Role = "Account rep", Email = "dana.w@example.com", Phone = "555-0142" }],
        },
        new()
        {
            Id = 3, Company = "Northfield Imaging (demo)", Kind = "Manufacturer", Website = "", Notes = "Image sensor and lens samples.",
            Contacts =
            [
                new() { Id = 3, Name = "Priya Raman", Role = "Field applications engineer", Email = "priya.r@example.com", Phone = "555-0188" },
                new() { Id = 4, Name = "Tom Becker", Role = "Regional sales", Email = "tom.b@example.com" },
            ],
        },
        new()
        {
            Id = 4, Company = "Bluegrass PCB (demo)", Kind = "Board fab and assembly", Website = "", Notes = "Quick-turn 4-layer, 5-day assembly.",
            Contacts = [new() { Id = 5, Name = "Marcus Lee", Role = "Quotes and CAM", Email = "quotes@example.com", Phone = "555-0110" }],
        },
        new()
        {
            Id = 5, Company = "Coaxial Link Co. (demo)", Kind = "Manufacturer", Website = "", Notes = "Serializer / deserializer and connectors.",
            Contacts = [new() { Id = 6, Name = "Elena Ortiz", Role = "Applications", Email = "elena.o@example.com" }],
        },
    ];

    public static List<Design> Designs()
    {
        var t = DateTime.Today;
        var camera = new Design
        {
            Id = 1, Number = "D-001", Name = "Automotive rear-view camera module",
            Summary = "A compact camera for the back of a vehicle: image sensor, lens, and a video link over one coax cable to the dash display.",
            Revision = "B", Stage = Stage.Prototype, Owner = "Brad Rogers",
            StartDate = t.AddMonths(-7), TargetDate = t.AddMonths(4), Budget = 18000, Spent = 9650, BuildQty = 10,
            Notes =
            [
                new() { Date = t.AddMonths(-6), Title = "Sensor choice", Tags = "sensor, optics", Body = "Compared three 2 MP automotive sensors. Picked the one with the best low-light score in the demo samples; HDR needed for headlight glare." },
                new() { Date = t.AddMonths(-5), Title = "Video link over coax", Tags = "link, power", Body = "Use a serializer that sends video and receives power on the same coax (power over coax). Keeps the harness to one cable." },
                new() { Date = t.AddMonths(-2), Title = "Rev A bring-up", Tags = "rev A, test", Body = "Image OK. Link drops above 70 °C in the oven: serializer runs hot. Need a bigger thermal pad and copper pour in Rev B." },
                new() { Date = t.AddDays(-9), Title = "Housing seal", Tags = "mechanical", Body = "Two-part housing with an O-ring. Ask the enclosure shop about IP67 test cost." },
            ],
            Requirements =
            [
                new() { Category = "Power", Text = "Runs from vehicle supply over the coax", Target = "9–16 V", Verified = true, VerifiedBy = "Rev A bench test" },
                new() { Category = "Environment", Text = "Operating temperature", Target = "−40 to 85 °C", Verified = false, VerifiedBy = "" },
                new() { Category = "Video", Text = "Resolution and frame rate", Target = "1920 × 1080 at 30 fps", Verified = true, VerifiedBy = "Rev A bench test" },
                new() { Category = "Video", Text = "Cable length to display", Target = "Up to 15 m coax", Verified = false },
                new() { Category = "Environment", Text = "Dust and water sealing", Target = "IP67", Verified = false },
                new() { Category = "EMC", Text = "ESD on connector", Target = "±8 kV contact", Verified = false },
            ],
            Bom =
            [
                new() { RefDes = "U1", Mpn = "NI-IS2M-AUTO", Manufacturer = "Northfield Imaging (demo)", Description = "2 MP automotive image sensor, HDR", Qty = 1, UnitCost = 14.80m, SupplierId = 3, LeadTimeWeeks = 16, Lifecycle = Lifecycle.Active },
                new() { RefDes = "U2", Mpn = "CL-SER-913", Manufacturer = "Coaxial Link Co. (demo)", Description = "Video serializer with power over coax", Qty = 1, UnitCost = 9.25m, SupplierId = 5, LeadTimeWeeks = 10, Lifecycle = Lifecycle.Active },
                new() { RefDes = "U3", Mpn = "PM-BUCK-3V3", Manufacturer = "Generic (demo)", Description = "Buck regulator, 3.3 V 1 A", Qty = 1, UnitCost = 1.45m, SupplierId = 1, LeadTimeWeeks = 4, Lifecycle = Lifecycle.Active },
                new() { RefDes = "U4", Mpn = "PM-LDO-1V8-OLD", Manufacturer = "Generic (demo)", Description = "LDO, 1.8 V core", Qty = 1, UnitCost = 0.62m, SupplierId = 1, LeadTimeWeeks = 6, Lifecycle = Lifecycle.NotForNewDesigns, Alternates = "PM-LDO-1V8-B" },
                new() { RefDes = "Y1", Mpn = "XT-27M-AUTO", Manufacturer = "Generic (demo)", Description = "27 MHz crystal, automotive grade", Qty = 1, UnitCost = 0.48m, SupplierId = 2, LeadTimeWeeks = 8 },
                new() { RefDes = "J1", Mpn = "FAKRA-PCB-Z", Manufacturer = "Coaxial Link Co. (demo)", Description = "Coax connector, right angle", Qty = 1, UnitCost = 3.20m, SupplierId = 5, LeadTimeWeeks = 14 },
                new() { RefDes = "L1, L2", Mpn = "IND-POC-10U", Manufacturer = "Generic (demo)", Description = "Power-over-coax inductor, 10 µH", Qty = 2, UnitCost = 0.85m, SupplierId = 2, LeadTimeWeeks = 5 },
                new() { RefDes = "C1–C24", Mpn = "CAP-0402-MIX", Manufacturer = "Generic (demo)", Description = "Ceramic capacitors, assorted", Qty = 24, UnitCost = 0.02m, SupplierId = 2, LeadTimeWeeks = 2 },
                new() { RefDes = "D1", Mpn = "TVS-ESD-CX", Manufacturer = "Generic (demo)", Description = "ESD protection on the coax line", Qty = 1, UnitCost = 0.38m, SupplierId = 1, LeadTimeWeeks = 3 },
                new() { RefDes = "LENS1", Mpn = "NI-LENS-190", Manufacturer = "Northfield Imaging (demo)", Description = "Wide-angle lens, 190° field of view", Qty = 1, UnitCost = 11.50m, SupplierId = 3, LeadTimeWeeks = 12 },
                new() { RefDes = "PCB", Mpn = "D-001-RevB", Manufacturer = "Bluegrass PCB (demo)", Description = "4-layer board, 25 × 25 mm", Qty = 1, UnitCost = 6.40m, SupplierId = 4, LeadTimeWeeks = 2 },
            ],
            Conversations =
            [
                new() { Date = t.AddDays(-20), SupplierId = 3, With = "Priya Raman", Channel = Channel.Call, Summary = "Sensor register settings for HDR; she will send the tuning file.", FollowUp = t.AddDays(-3) },
                new() { Date = t.AddDays(-12), SupplierId = 4, With = "Marcus Lee", Channel = Channel.Email, Summary = "Quote for 10 Rev B boards with assembly; asked for 5-day turn.", FollowUp = t.AddDays(4) },
                new() { Date = t.AddDays(-6), SupplierId = 5, With = "Elena Ortiz", Channel = Channel.Meeting, Summary = "Reviewed Rev A link drop; recommended thermal pad change and a 2nd ground via row.", Done = true },
                new() { Date = t.AddDays(-2), SupplierId = 1, With = "Sales desk", Channel = Channel.Email, Summary = "Asked for a replacement for the 1.8 V LDO marked not for new designs.", FollowUp = t.AddDays(6) },
            ],
            Files =
            [
                new() { Revision = "A", Kind = FileKind.Schematic, Name = "D-001_RevA_schematic.pdf", Added = t.AddMonths(-4) },
                new() { Revision = "A", Kind = FileKind.Gerber, Name = "D-001_RevA_gerbers.zip", Added = t.AddMonths(-4) },
                new() { Revision = "A", Kind = FileKind.Drill, Name = "D-001_RevA_drill.drl", Added = t.AddMonths(-4) },
                new() { Revision = "A", Kind = FileKind.BomExport, Name = "D-001_RevA_bom.csv", Added = t.AddMonths(-4) },
                new() { Revision = "A", Kind = FileKind.PickAndPlace, Name = "D-001_RevA_pnp.csv", Added = t.AddMonths(-4) },
                new() { Revision = "B", Kind = FileKind.Schematic, Name = "D-001_RevB_schematic.pdf", Added = t.AddDays(-10), Note = "Thermal pad and LDO change" },
                new() { Revision = "B", Kind = FileKind.Gerber, Name = "D-001_RevB_gerbers.zip", Added = t.AddDays(-8) },
                new() { Revision = "B", Kind = FileKind.Cad3D, Name = "D-001_RevB_board.step", Added = t.AddDays(-8) },
                new() { Revision = "B", Kind = FileKind.Datasheet, Name = "NI-IS2M-AUTO_datasheet.pdf", Added = t.AddMonths(-6) },
            ],
            Tasks =
            [
                new() { Name = "Rev A bring-up", Owner = "Brad", Start = t.AddMonths(-3), Due = t.AddMonths(-2), Pct = 100 },
                new() { Name = "Thermal fix and Rev B layout", Owner = "Brad", Start = t.AddDays(-45), Due = t.AddDays(-5), Pct = 85 },
                new() { Name = "Order Rev B boards and parts", Owner = "Brad", Start = t.AddDays(-4), Due = t.AddDays(14), Pct = 20 },
                new() { Name = "Rev B oven and link-length tests", Owner = "Brad", Start = t.AddDays(30), Due = t.AddDays(60), Pct = 0 },
                new() { Name = "IP67 seal test", Owner = "Enclosure shop", Start = t.AddDays(70), Due = t.AddDays(95), Pct = 0 },
                new() { Name = "Rev B boards arrive", Start = t.AddDays(24), Due = t.AddDays(24), Milestone = true },
                new() { Name = "Design freeze", Start = t.AddMonths(4), Due = t.AddMonths(4), Milestone = true },
            ],
            Builds =
            [
                new() { Number = "Build 1", Date = t.AddMonths(-3), Revision = "A", Qty = 5, Result = "4 of 5 working", Issues = "One board had a solder bridge on U2. Link drops above 70 °C." },
            ],
            Changes =
            [
                new() { Number = "CR-1", Date = t.AddDays(-40), FromRev = "A", ToRev = "B", Reason = "Serializer overheating: larger thermal pad, more copper, extra ground vias.", Status = "Done" },
                new() { Number = "CR-2", Date = t.AddDays(-2), FromRev = "B", ToRev = "C", Reason = "Replace the 1.8 V LDO that is not for new designs.", Status = "Open" },
            ],
        };

        var logger = new Design
        {
            Id = 2, Number = "D-002", Name = "Bridge strain data logger",
            Summary = "Battery-powered logger that reads four strain gauges and sends daily summaries over cellular.",
            Revision = "A", Stage = Stage.Schematic, Owner = "Brad Rogers",
            StartDate = t.AddMonths(-2), TargetDate = t.AddMonths(6), Budget = 9500, Spent = 1200, BuildQty = 5,
            Notes = [new() { Date = t.AddDays(-30), Title = "Power budget", Tags = "power", Body = "Target 1 year on a D-cell pack: sleep current must stay under 20 µA." }],
            Requirements =
            [
                new() { Category = "Power", Text = "Battery life", Target = "12 months" },
                new() { Category = "Inputs", Text = "Strain channels", Target = "4 full-bridge" },
            ],
            Bom =
            [
                new() { RefDes = "U1", Mpn = "ADC-24-4CH", Manufacturer = "Generic (demo)", Description = "24-bit 4-channel bridge ADC", Qty = 1, UnitCost = 7.90m, SupplierId = 1, LeadTimeWeeks = 9 },
                new() { RefDes = "U2", Mpn = "MCU-LP-M0", Manufacturer = "Generic (demo)", Description = "Low-power microcontroller", Qty = 1, UnitCost = 2.60m, SupplierId = 2, LeadTimeWeeks = 6 },
                new() { RefDes = "M1", Mpn = "CELL-LTE-M", Manufacturer = "Generic (demo)", Description = "LTE-M cellular module", Qty = 1, UnitCost = 18.00m, SupplierId = 1, LeadTimeWeeks = 20 },
            ],
            Tasks =
            [
                new() { Name = "Schematic", Owner = "Brad", Start = t.AddDays(-20), Due = t.AddDays(25), Pct = 40 },
                new() { Name = "Layout", Owner = "Brad", Start = t.AddDays(26), Due = t.AddDays(55), Pct = 0 },
            ],
        };

        var sensor = new Design
        {
            Id = 3, Number = "D-003", Name = "Pavement temperature probe",
            Summary = "Small probe for pavement temperature at three depths, for a research test section.",
            Revision = "C", Stage = Stage.Production, Owner = "Brad Rogers",
            StartDate = t.AddMonths(-14), TargetDate = t.AddMonths(-2), Budget = 4000, Spent = 3720, BuildQty = 20,
            Bom =
            [
                new() { RefDes = "U1", Mpn = "TEMP-DIG-3", Manufacturer = "Generic (demo)", Description = "Digital temperature sensor", Qty = 3, UnitCost = 1.10m, SupplierId = 2, LeadTimeWeeks = 4 },
                new() { RefDes = "PCB", Mpn = "D-003-RevC", Manufacturer = "Bluegrass PCB (demo)", Description = "2-layer strip board", Qty = 1, UnitCost = 2.30m, SupplierId = 4, LeadTimeWeeks = 2 },
            ],
            Builds = [new() { Number = "Build 3", Date = t.AddMonths(-2), Revision = "C", Qty = 20, Result = "20 of 20 passed", Issues = "" }],
        };

        var dashcam = new Design
        {
            Id = 4, Number = "D-004", Name = "Work-zone speed display",
            Summary = "Solar speed sign for work zones; idea stage while the camera module is finished.",
            Stage = Stage.OnHold, Owner = "Brad Rogers", Budget = 0,
            Notes = [new() { Date = t.AddMonths(-1), Title = "Idea", Tags = "idea", Body = "Reuse the camera's power stage; radar module instead of image sensor." }],
        };

        var all = new List<Design> { camera, logger, sensor, dashcam };
        foreach (var d in all) Ids.FillAll(d);
        return all;
    }
}
