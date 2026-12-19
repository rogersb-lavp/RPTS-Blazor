namespace Designs.Core;

/// <summary>What the demo seeds into an empty database.</summary>
public sealed record DemoSet(List<Supplier> Suppliers, List<Part> Parts, List<Design> Designs, List<DemoFile> Files, List<DemoRelease> Releases);

/// <summary>A demo vault file and the text that stands in for its contents.</summary>
public sealed record DemoFile(int DesignId, string Revision, FileKind Kind, string Name, string Note, DateTime Added, string Content);

/// <summary>A revision released in the demo's past, with the design as it stood then.</summary>
public sealed record DemoRelease(Design StateAtRelease, DateTime When, string By, string ChangeNumber, string Note);

/// <summary>
/// Invented designs, parts and suppliers, seeded into an empty database so the app can be shown straight away.
/// Part numbers, makers and prices are made up. Dates are relative to today so the dashboard always has something to show.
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

    /// <summary>Library parts: (number, description, category, lifecycle, cost, lead weeks, maker, MPN, supplier id, alternates).</summary>
    private static List<Part> Parts() =>
    [
        P(1, "2 MP automotive image sensor, HDR", "Sensor", Lifecycle.Active, 14.80m, 16, ("Northfield Imaging (demo)", "NI-IS2M-AUTO", 3)),
        P(2, "Video serializer with power over coax", "IC", Lifecycle.Active, 9.25m, 10, ("Coaxial Link Co. (demo)", "CL-SER-913", 5)),
        P(3, "Buck regulator, 3.3 V 1 A", "Power", Lifecycle.Active, 1.45m, 4, ("Generic (demo)", "PM-BUCK-3V3", 1)),
        P(4, "LDO regulator, 1.8 V core", "Power", Lifecycle.NotForNewDesigns, 0.62m, 6, ("Generic (demo)", "PM-LDO-1V8-OLD", 1)),
        P(5, "27 MHz crystal, automotive grade", "Timing", Lifecycle.Active, 0.48m, 8, ("Generic (demo)", "XT-27M-AUTO", 2)),
        P(6, "Coax connector, right angle", "Connector", Lifecycle.Active, 3.20m, 14, ("Coaxial Link Co. (demo)", "FAKRA-PCB-Z", 5)),
        P(7, "Power-over-coax inductor, 10 µH", "Passive", Lifecycle.Active, 0.85m, 5, ("Generic (demo)", "IND-POC-10U", 2), ("Generic (demo)", "IND-POC-10U-B", 1)),
        P(8, "Ceramic capacitors, assorted 0402", "Passive", Lifecycle.Active, 0.02m, 2, ("Generic (demo)", "CAP-0402-MIX", 2), ("Generic (demo)", "CAP-0402-MIX-K", 1)),
        P(9, "ESD protection, coax line", "Protection", Lifecycle.Active, 0.38m, 3, ("Generic (demo)", "TVS-ESD-CX", 1)),
        P(10, "Wide-angle lens, 190° field of view", "Optics", Lifecycle.Active, 11.50m, 12, ("Northfield Imaging (demo)", "NI-LENS-190", 3)),
        P(11, "Camera board, 4-layer 25 × 25 mm, Rev A", "PCB", Lifecycle.Obsolete, 6.10m, 2, ("Bluegrass PCB (demo)", "D-001-RevA", 4)),
        P(12, "Camera board, 4-layer 25 × 25 mm, Rev B", "PCB", Lifecycle.Active, 6.40m, 2, ("Bluegrass PCB (demo)", "D-001-RevB", 4)),
        P(13, "Power-over-coax inductor, 4.7 µH", "Passive", Lifecycle.Obsolete, 0.70m, 5, ("Generic (demo)", "IND-POC-4U7", 2)),
        P(14, "24-bit 4-channel bridge ADC", "IC", Lifecycle.Active, 7.90m, 9, ("Generic (demo)", "ADC-24-4CH", 1)),
        P(15, "Low-power microcontroller", "IC", Lifecycle.Active, 2.60m, 6, ("Generic (demo)", "MCU-LP-M0", 2)),
        P(16, "LTE-M cellular module", "RF", Lifecycle.Active, 18.00m, 20, ("Generic (demo)", "CELL-LTE-M", 1)),
        P(17, "Digital temperature sensor", "Sensor", Lifecycle.Active, 1.10m, 4, ("Generic (demo)", "TEMP-DIG-3", 2)),
        P(18, "Probe strip board, 2-layer, Rev C", "PCB", Lifecycle.Active, 2.30m, 2, ("Bluegrass PCB (demo)", "D-003-RevC", 4)),
    ];

    private static Part P(int id, string desc, string cat, Lifecycle life, decimal cost, int lead, params (string Maker, string Mpn, int Supplier)[] sources) => new()
    {
        Id = id, Number = $"P-{id:0000}", Description = desc, Category = cat, Lifecycle = life, UnitCost = cost, LeadTimeWeeks = lead,
        Sources = sources.Select((s, i) => new ManufacturerPart { Manufacturer = s.Maker, Mpn = s.Mpn, SupplierId = s.Supplier, Approved = true, Preferred = i == 0 }).ToList(),
    };

    private static BomLine L(string refDes, int partId, int qty = 1) => new() { RefDes = refDes, PartId = partId, Qty = qty };

    public static DemoSet Build()
    {
        var t = DateTime.Today;

        // ---- D-001 camera: Rev A released 4 months ago; Rev B in work, its change request approved and ready to release.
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
                new() { Category = "Environment", Text = "Operating temperature", Target = "−40 to 85 °C", Verified = false },
                new() { Category = "Video", Text = "Resolution and frame rate", Target = "1920 × 1080 at 30 fps", Verified = true, VerifiedBy = "Rev A bench test" },
                new() { Category = "Video", Text = "Cable length to display", Target = "Up to 15 m coax", Verified = false },
                new() { Category = "Environment", Text = "Dust and water sealing", Target = "IP67", Verified = false },
                new() { Category = "EMC", Text = "ESD on connector", Target = "±8 kV contact", Verified = false },
            ],
            Bom =
            [
                L("U1", 1), L("U2", 2), L("U3", 3), L("U4", 4), L("Y1", 5), L("J1", 6), L("L1, L2", 7, 2),
                L("C1–C24", 8, 24), L("D1", 9), L("LENS1", 10), L("PCB", 12),
            ],
            Conversations =
            [
                new() { Date = t.AddDays(-20), SupplierId = 3, With = "Priya Raman", Channel = Channel.Call, Summary = "Sensor register settings for HDR; she will send the tuning file.", FollowUp = t.AddDays(-3) },
                new() { Date = t.AddDays(-12), SupplierId = 4, With = "Marcus Lee", Channel = Channel.Email, Summary = "Quote for 10 Rev B boards with assembly; asked for 5-day turn.", FollowUp = t.AddDays(4) },
                new() { Date = t.AddDays(-6), SupplierId = 5, With = "Elena Ortiz", Channel = Channel.Meeting, Summary = "Reviewed Rev A link drop; recommended thermal pad change and a 2nd ground via row.", Done = true },
                new() { Date = t.AddDays(-2), SupplierId = 1, With = "Sales desk", Channel = Channel.Email, Summary = "Asked for a replacement for the 1.8 V LDO marked not for new designs.", FollowUp = t.AddDays(6) },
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
                new() { Number = "CR-1", Date = t.AddDays(-40), FromRev = "A", ToRev = "B", Reason = "Serializer overheating: larger thermal pad, more copper, extra ground vias. Add ESD diode on the coax line; 10 µH coax inductors.", Status = ChangeStatus.Approved },
                new() { Number = "CR-2", Date = t.AddDays(-2), FromRev = "B", ToRev = "C", Reason = "Replace the 1.8 V LDO that is not for new designs.", Status = ChangeStatus.Draft },
            ],
        };

        // The camera as it stood when Rev A was released: older inductor, no ESD diode, Rev A board, fewer verified requirements.
        var cameraRevA = Clone(camera);
        cameraRevA.Revision = "A";
        cameraRevA.Stage = Stage.Prototype;
        cameraRevA.Bom =
        [
            L("U1", 1), L("U2", 2), L("U3", 3), L("U4", 4), L("Y1", 5), L("J1", 6), L("L1, L2", 13, 2),
            L("C1–C22", 8, 22), L("LENS1", 10), L("PCB", 11),
        ];
        foreach (var r in cameraRevA.Requirements) { r.Verified = false; r.VerifiedBy = ""; }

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
            Bom = [L("U1", 14), L("U2", 15), L("M1", 16), L("C1–C12", 8, 12)],
            Tasks =
            [
                new() { Name = "Schematic", Owner = "Brad", Start = t.AddDays(-20), Due = t.AddDays(25), Pct = 40 },
                new() { Name = "Layout", Owner = "Brad", Start = t.AddDays(26), Due = t.AddDays(55), Pct = 0 },
            ],
        };

        // ---- D-003 probe: Rev C released and in production; Rev D opened for in-work changes.
        var probe = new Design
        {
            Id = 3, Number = "D-003", Name = "Pavement temperature probe",
            Summary = "Small probe for pavement temperature at three depths, for a research test section.",
            Revision = "D", Stage = Stage.Production, Owner = "Brad Rogers",
            StartDate = t.AddMonths(-14), TargetDate = t.AddMonths(-2), Budget = 4000, Spent = 3720, BuildQty = 20,
            Bom = [L("U1–U3", 17, 3), L("PCB", 18)],
            Builds = [new() { Number = "Build 3", Date = t.AddMonths(-2), Revision = "C", Qty = 20, Result = "20 of 20 passed", Issues = "" }],
            Changes = [new() { Number = "CR-4", Date = t.AddMonths(-3), FromRev = "B", ToRev = "C", Reason = "Third sensor depth; longer strip board.", Status = ChangeStatus.Approved }],
        };
        var probeRevC = Clone(probe);
        probeRevC.Revision = "C";

        var display = new Design
        {
            Id = 4, Number = "D-004", Name = "Work-zone speed display",
            Summary = "Solar speed sign for work zones; idea stage while the camera module is finished.",
            Stage = Stage.OnHold, Owner = "Brad Rogers",
            Notes = [new() { Date = t.AddMonths(-1), Title = "Idea", Tags = "idea", Body = "Reuse the camera's power stage; radar module instead of image sensor." }],
        };

        var designs = new List<Design> { camera, logger, probe, display };
        foreach (var d in designs) Ids.FillAll(d);
        foreach (var d in new[] { cameraRevA, probeRevC }) Ids.FillAll(d);

        static string Text(string name, string what) => $"Demo placeholder for {name}.\n{what}\nReplace it by checking out the file and checking in the real one.\n";
        var files = new List<DemoFile>
        {
            new(1, "A", FileKind.Schematic, "D-001_RevA_schematic.pdf", "", t.AddMonths(-4), Text("D-001_RevA_schematic.pdf", "Schematic, Rev A.")),
            new(1, "A", FileKind.Gerber, "D-001_RevA_gerbers.zip", "", t.AddMonths(-4), Text("D-001_RevA_gerbers.zip", "Gerber set, Rev A.")),
            new(1, "A", FileKind.Drill, "D-001_RevA_drill.drl", "", t.AddMonths(-4), Text("D-001_RevA_drill.drl", "Drill file, Rev A.")),
            new(1, "A", FileKind.BomExport, "D-001_RevA_bom.csv", "", t.AddMonths(-4), "Ref,MPN,Qty\nU1,NI-IS2M-AUTO,1\nU2,CL-SER-913,1\n"),
            new(1, "A", FileKind.PickAndPlace, "D-001_RevA_pnp.csv", "", t.AddMonths(-4), "Ref,X,Y,Rot,Side\nU1,12.5,12.5,0,Top\n"),
            new(1, "B", FileKind.Schematic, "D-001_RevB_schematic.pdf", "Thermal pad and ESD changes", t.AddDays(-10), Text("D-001_RevB_schematic.pdf", "Schematic, Rev B.")),
            new(1, "B", FileKind.Gerber, "D-001_RevB_gerbers.zip", "", t.AddDays(-8), Text("D-001_RevB_gerbers.zip", "Gerber set, Rev B.")),
            new(1, "B", FileKind.Drill, "D-001_RevB_drill.drl", "", t.AddDays(-8), Text("D-001_RevB_drill.drl", "Drill file, Rev B.")),
            new(1, "B", FileKind.BomExport, "D-001_RevB_bom.csv", "", t.AddDays(-8), "Ref,MPN,Qty\nU1,NI-IS2M-AUTO,1\nD1,TVS-ESD-CX,1\n"),
            new(1, "B", FileKind.PickAndPlace, "D-001_RevB_pnp.csv", "", t.AddDays(-8), "Ref,X,Y,Rot,Side\nU1,12.5,12.5,0,Top\nD1,3.0,20.5,90,Top\n"),
            new(1, "B", FileKind.Cad3D, "D-001_RevB_board.step", "", t.AddDays(-8), Text("D-001_RevB_board.step", "3D board model, Rev B.")),
            new(1, "B", FileKind.Datasheet, "NI-IS2M-AUTO_datasheet.pdf", "", t.AddMonths(-6), Text("NI-IS2M-AUTO_datasheet.pdf", "Sensor datasheet.")),
            new(3, "C", FileKind.Schematic, "D-003_RevC_schematic.pdf", "", t.AddMonths(-3), Text("D-003_RevC_schematic.pdf", "Schematic, Rev C.")),
            new(3, "C", FileKind.Gerber, "D-003_RevC_gerbers.zip", "", t.AddMonths(-3), Text("D-003_RevC_gerbers.zip", "Gerber set, Rev C.")),
        };

        var releases = new List<DemoRelease>
        {
            new(cameraRevA, t.AddMonths(-4), "Brad Rogers", "", "First release for Build 1."),
            new(probeRevC, t.AddMonths(-3), "Brad Rogers", "CR-4", "Production release."),
        };

        return new DemoSet(Suppliers(), Parts(), designs, files, releases);
    }

    private static Design Clone(Design d) => System.Text.Json.JsonSerializer.Deserialize<Design>(System.Text.Json.JsonSerializer.Serialize(d))!;
}
