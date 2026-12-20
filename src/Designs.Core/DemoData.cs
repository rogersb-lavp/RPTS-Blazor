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
        Id = id, Number = $"P-{id:0000}", Description = desc, Category = PartCategories.Suggest(cat, desc) is { } dk ? PartCategories.Name(dk) : cat, Lifecycle = life, UnitCost = cost, LeadTimeWeeks = lead,
        Sources = sources.Select((s, i) => new ManufacturerPart { Manufacturer = s.Maker, Mpn = s.Mpn, SupplierId = s.Supplier, Approved = true, Preferred = i == 0 }).ToList(),
    };

    private static BomLine L(string refDes, int partId, int qty = 1) => new() { RefDes = refDes, PartId = partId, Qty = qty };

    private static Requirement R(int id, string ident, int doc, string cat, string text, string target, string priority, int[] parents, int[] methods,
        string blocks = "", List<DesignRef>? refs = null, int[]? scraps = null) => new()
    {
        Id = id, Identifier = ident, DocId = doc, Category = cat, Text = text, Target = target, Priority = priority,
        ParentIds = [.. parents], MethodIds = [.. methods], Blocks = blocks, DesignRefs = refs ?? [], ScrapIds = [.. scraps ?? []],
    };

    private static VvActivity A(int id, string name, string desc, string expected, int[] methods, string owner, string tags, params (int Req, VvResult Result, DateTime? When)[] checks) => new()
    {
        Id = id, Name = name, Description = desc, ExpectedResults = expected, MethodIds = [.. methods], Owner = owner, Tags = tags,
        Checks = checks.Select(c => new VvCheck { RequirementId = c.Req, Result = c.Result, Date = c.When }).ToList(),
    };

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
            ReqNodes =
            [
                new() { Id = 1, Name = "0 Customer Requirements", IsFolder = true, Sort = 0 },
                new() { Id = 2, ParentId = 1, Name = "Customer_Requirements", Prefix = "CUS", Sort = 0 },
                new() { Id = 3, Name = "1 System Requirements", IsFolder = true, Sort = 1 },
                new() { Id = 4, ParentId = 3, Name = "Camera_System", Prefix = "SYS", Sort = 0 },
                new() { Id = 5, Name = "2 Electronics Requirements", IsFolder = true, Sort = 2 },
                new() { Id = 6, ParentId = 5, Name = "Camera_PCB", Prefix = "CAM", Sort = 0 },
                new() { Id = 7, ParentId = 5, Name = "Power_and_Link", Prefix = "PWR", Sort = 1 },
                new() { Id = 8, Name = "3 Firmware Requirements", IsFolder = true, Sort = 3 },
                new() { Id = 9, ParentId = 8, Name = "Sensor_Firmware", Prefix = "FW", Sort = 0 },
                new() { Id = 10, Name = "9 Company Standards", IsFolder = true, Sort = 9 },
                new() { Id = 11, ParentId = 10, Name = "Electronics_Standards", Prefix = "CES", Sort = 0 },
            ],
            VvMethods = Reqs.DefaultMethods(),
            Requirements =
            [
                R(1, "CUS-001", 2, "Customer", "The driver shall see a clear image behind the vehicle, day and night.", "", "Must", [], [6]),
                R(2, "CUS-002", 2, "Customer", "The camera shall survive car washes, rain and road salt for the life of the vehicle.", "", "Must", [], [6]),
                R(3, "CUS-003", 2, "Customer", "The camera shall connect to the dash display with a single cable.", "", "Must", [], [6], scraps: [2]),
                R(4, "SYS-001", 4, "Power", "The camera shall operate from vehicle supply between 9 V and 16 V.", "9–16 V", "Must", [3], [2]),
                R(5, "SYS-002", 4, "Environment", "The camera shall operate from −40 °C to 85 °C ambient.", "−40 to 85 °C", "Must", [2], [2, 4]),
                R(6, "SYS-003", 4, "Video", "The camera shall output 1920 × 1080 video at 30 fps.", "1080p30", "Must", [1], [2, 3]),
                R(7, "SYS-004", 4, "Environment", "The camera housing shall be sealed to IP67.", "IP67", "Must", [2], [2]),
                R(8, "SYS-005", 4, "Video", "The video link shall work over up to 15 m of coax.", "15 m", "Should", [3], [2]),
                R(9, "CAM-001", 6, "Sensor", "The image sensor shall support HDR to handle headlight glare.", "HDR", "Must", [6, 1], [1, 2], "Camera PCB", [new() { Kind = RefKind.BomLine, TargetId = 1, Label = "U1 image sensor" }], scraps: [1]),
                R(10, "CAM-002", 6, "Thermal", "The serializer shall stay below 105 °C junction temperature at 85 °C ambient.", "< 105 °C", "Must", [5], [4, 2], "Camera PCB", [new() { Kind = RefKind.BomLine, TargetId = 2, Label = "U2 serializer" }], scraps: [3, 4]),
                R(11, "PWR-001", 7, "Power", "The board shall take its power over the coax through 10 µH inductors.", "10 µH", "Must", [3, 4], [1], "Camera PCB", [new() { Kind = RefKind.BomLine, TargetId = 7, Label = "L1, L2 inductors" }], scraps: [2]),
                R(12, "PWR-002", 7, "EMC", "The coax line shall have ESD protection rated ±8 kV contact.", "±8 kV", "Must", [2, 14], [1, 2], "Camera PCB", [new() { Kind = RefKind.BomLine, TargetId = 9, Label = "D1 ESD diode" }]),
                R(13, "FW-001", 9, "Firmware", "The firmware shall load the HDR tuning settings within 500 ms of power-up.", "500 ms", "Should", [9], [3], "Sensor firmware"),
                R(14, "CES-001", 11, "EMC", "All exposed connectors shall withstand ±8 kV contact ESD without damage.", "±8 kV", "Must", [], [2]),
            ],
            VvActivities =
            [
                A(1, "Rev A bench test", "Power, image and link checks on Build 1 boards.", "All measurements in range, captured in the test report.", [2], "Brad Rogers", "rev A",
                    (4, VvResult.Passed, t.AddMonths(-3)), (6, VvResult.Passed, t.AddMonths(-3)), (9, VvResult.Passed, t.AddMonths(-3))),
                A(2, "Rev B oven test", "Run the camera from −40 to 85 °C and watch for link drops.", "No link drops; image stable across the range.", [2], "Brad Rogers", "rev B, planned",
                    (5, VvResult.NotRun, null), (10, VvResult.NotRun, null)),
                A(3, "Thermal simulation", "Board-level thermal model with the larger pad and extra copper.", "Serializer junction below 105 °C at 85 °C ambient.", [4], "Brad Rogers", "rev B",
                    (10, VvResult.Passed, t.AddDays(-30))),
                A(4, "Rev B design review", "Peer review of the Rev B schematic and layout.", "Action items closed; ready for fabrication.", [1], "Brad Rogers", "for review",
                    (9, VvResult.Passed, t.AddDays(-12)), (11, VvResult.Passed, t.AddDays(-12)), (12, VvResult.NotRun, null)),
                A(5, "Link-length test", "Video over 5, 10 and 15 m of coax.", "Clean image at every length.", [2], "Brad Rogers", "planned",
                    (8, VvResult.NotRun, null)),
                A(6, "IP67 seal test", "Dust and immersion test of the sealed housing.", "No ingress; camera works after the test.", [2], "Enclosure shop", "planned",
                    (7, VvResult.NotRun, null)),
                A(7, "Rev A ESD gun test", "Contact discharge on the coax connector.", "No damage, no reset at ±8 kV.", [2], "Brad Rogers", "rev A",
                    (12, VvResult.Failed, t.AddMonths(-3)), (14, VvResult.Failed, t.AddMonths(-3))),
                A(8, "Firmware start-up test", "Time from power-up to tuned HDR image.", "Under 500 ms every time across 20 power cycles.", [3], "Brad Rogers", "",
                    (13, VvResult.Passed, t.AddDays(-20))),
                A(9, "Customer validation drive", "Night and day drives with the display in a test vehicle.", "Drivers rate the image clear.", [6], "Brad Rogers", "planned",
                    (1, VvResult.NotRun, null), (2, VvResult.NotRun, null), (3, VvResult.NotRun, null)),
            ],
            Scraps =
            [
                new() { Id = 1, Date = t.AddDays(-20), Text = "Priya: HDR is a must; headlights behind the car wash out a non-HDR sensor.", Source = "Call with Priya Raman", Tags = "sensor" },
                new() { Id = 2, Date = t.AddMonths(-5), Text = "Keep the harness to one cable: video and power on the same coax.", Source = "Research note: Video link over coax", Tags = "link, power" },
                new() { Id = 3, Date = t.AddMonths(-2), Text = "Rev A link dropped above 70 °C in the oven.", Source = "Rev A bring-up", Tags = "thermal" },
                new() { Id = 4, Date = t.AddDays(-6), Text = "Elena: serializer runs hot; larger thermal pad and more copper should fix it.", Source = "Meeting with Elena Ortiz", Tags = "thermal" },
                new() { Id = 5, Date = t.AddDays(-9), Text = "Enclosure shop can run the IP67 test once the Rev B housings are in.", Source = "Email from the enclosure shop", Tags = "mechanical" },
                new() { Id = 6, Date = t.AddDays(-4), Text = "Customer wants the picture on screen within 2 s of shifting into reverse.", Source = "Customer call", Tags = "timing" },
                new() { Id = 7, Date = t.AddDays(-3), Text = "Sensor start-up plus link lock takes about 600 ms on Rev A.", Source = "Bench measurement", Tags = "timing" },
                new() { Id = 8, Date = t.AddDays(-1), Text = "Display needs a valid frame before it switches to the camera input.", Source = "Display datasheet", Tags = "timing" },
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
        cameraRevA.VvActivities = [];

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
        foreach (var d in designs) { Ids.FillAll(d); Reqs.Ensure(d); }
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
