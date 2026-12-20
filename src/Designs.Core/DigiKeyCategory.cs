using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Designs.Core;

/// <summary>DigiKey's top-level product categories, used to file parts in the library.</summary>
public enum DigiKeyCategory
{
    [Display(Name = "Anti-Static, ESD, Clean Room Products")] AntiStaticEsdCleanRoomProducts,
    [Display(Name = "Audio Products")] AudioProducts,
    [Display(Name = "Battery Products")] BatteryProducts,
    [Display(Name = "Boxes, Enclosures, Racks")] BoxesEnclosuresRacks,
    [Display(Name = "Cable Assemblies")] CableAssemblies,
    [Display(Name = "Cables, Wires")] CablesWires,
    [Display(Name = "Cables, Wires - Management")] CablesWiresManagement,
    [Display(Name = "Capacitors")] Capacitors,
    [Display(Name = "Circuit Protection")] CircuitProtection,
    [Display(Name = "Computer Equipment")] ComputerEquipment,
    [Display(Name = "Connectors, Interconnects")] ConnectorsInterconnects,
    [Display(Name = "Crystals, Oscillators, Resonators")] CrystalsOscillatorsResonators,
    [Display(Name = "Development Boards, Kits, Programmers")] DevelopmentBoardsKitsProgrammers,
    [Display(Name = "Discrete Semiconductor Products")] DiscreteSemiconductorProducts,
    [Display(Name = "Embedded Computers")] EmbeddedComputers,
    [Display(Name = "Fans, Blowers, Thermal Management")] FansBlowersThermalManagement,
    [Display(Name = "Filters")] Filters,
    [Display(Name = "Hardware, Fasteners, Accessories")] HardwareFastenersAccessories,
    [Display(Name = "Inductors, Coils, Chokes")] InductorsCoilsChokes,
    [Display(Name = "Industrial Automation and Controls")] IndustrialAutomationAndControls,
    [Display(Name = "Industrial Supplies")] IndustrialSupplies,
    [Display(Name = "Integrated Circuits (ICs)")] IntegratedCircuits,
    [Display(Name = "Isolators")] Isolators,
    [Display(Name = "Kits")] Kits,
    [Display(Name = "Labels, Signs, Barriers, Identification")] LabelsSignsBarriersIdentification,
    [Display(Name = "Line Protection, Distribution, Backups")] LineProtectionDistributionBackups,
    [Display(Name = "Magnetics - Transformer, Inductor Components")] MagneticsTransformerInductorComponents,
    [Display(Name = "Maker/DIY, Educational")] MakerDiyEducational,
    [Display(Name = "Memory Cards, Modules")] MemoryCardsModules,
    [Display(Name = "Motors, Actuators, Solenoids and Drivers")] MotorsActuatorsSolenoidsAndDrivers,
    [Display(Name = "Networking Solutions")] NetworkingSolutions,
    [Display(Name = "Optical Inspection Equipment")] OpticalInspectionEquipment,
    [Display(Name = "Optoelectronics")] Optoelectronics,
    [Display(Name = "Potentiometers, Variable Resistors")] PotentiometersVariableResistors,
    [Display(Name = "Power Supplies - Board Mount")] PowerSuppliesBoardMount,
    [Display(Name = "Power Supplies - External/Internal (Off-Board)")] PowerSuppliesExternalInternalOffBoard,
    [Display(Name = "Prototyping, Fabrication Products")] PrototypingFabricationProducts,
    [Display(Name = "Relays")] Relays,
    [Display(Name = "Resistors")] Resistors,
    [Display(Name = "RF and Wireless")] RfAndWireless,
    [Display(Name = "Sensors, Transducers")] SensorsTransducers,
    [Display(Name = "Soldering, Desoldering, Rework Products")] SolderingDesolderingReworkProducts,
    [Display(Name = "Switches")] Switches,
    [Display(Name = "Test and Measurement")] TestAndMeasurement,
    [Display(Name = "Tools")] Tools,
    [Display(Name = "Transformers")] Transformers,
    [Display(Name = "Uncategorized")] Uncategorized,
}

/// <summary>
/// The category is stored on a part as DigiKey's display name (e.g. "Integrated Circuits (ICs)"), so the
/// database keeps a readable text column and older free-typed categories still load.
/// </summary>
public static class PartCategories
{
    private static readonly Dictionary<DigiKeyCategory, string> ByValue = Enum.GetValues<DigiKeyCategory>().ToDictionary(
        c => c, c => typeof(DigiKeyCategory).GetField(c.ToString())!.GetCustomAttribute<DisplayAttribute>()?.Name ?? c.ToString());

    /// <summary>All display names, in DigiKey's (alphabetical) order.</summary>
    public static readonly IReadOnlyList<string> Names = Enum.GetValues<DigiKeyCategory>().Select(c => ByValue[c]).ToList();

    /// <summary>Our own categories, kept beside DigiKey's: the library's original short list, plus
    /// firmware and software, which are released and tracked like parts but aren't sold by DigiKey.</summary>
    public static readonly IReadOnlyList<string> Own =
        ["Connector", "Firmware", "IC", "Optics", "Passive", "PCB", "Power", "Protection", "RF", "Sensor", "Software", "Timing"];

    /// <summary>Every choice: DigiKey's first, then our own.</summary>
    public static readonly IReadOnlyList<string> All = [.. Names, .. Own];

    public static string Name(DigiKeyCategory c) => ByValue[c];

    /// <summary>True for any DigiKey or own category; those are never changed on start-up.</summary>
    public static bool IsKnown(string? name) => name is not null && All.Contains(name);

    public static DigiKeyCategory? Parse(string? name) =>
        ByValue.FirstOrDefault(kv => kv.Value.Equals(name?.Trim(), StringComparison.OrdinalIgnoreCase)) is { Value: not null } hit ? hit.Key : null;

    /// <summary>
    /// Best DigiKey category for an older free-typed category, reading the description for words that
    /// settle it (a "Passive" capacitor vs. inductor). Returns null when it can't tell, so nothing is guessed.
    /// </summary>
    public static DigiKeyCategory? Suggest(string? category, string? description)
    {
        if (Parse(category) is { } exact) return exact;
        var d = (description ?? "").ToLowerInvariant();
        var c = (category ?? "").Trim().ToLowerInvariant();
        bool Has(params string[] words) => words.Any(w => System.Text.RegularExpressions.Regex.IsMatch(d, $@"\b{System.Text.RegularExpressions.Regex.Escape(w)}"));

        if (Has("capacitor")) return DigiKeyCategory.Capacitors;
        if (Has("inductor", "choke", "ferrite bead")) return DigiKeyCategory.InductorsCoilsChokes;
        if (Has("potentiometer", "trimmer")) return DigiKeyCategory.PotentiometersVariableResistors;
        if (Has("resistor")) return DigiKeyCategory.Resistors;
        if (Has("crystal", "oscillator", "resonator")) return DigiKeyCategory.CrystalsOscillatorsResonators;
        if (Has("esd", "tvs", "fuse", "polyfuse")) return DigiKeyCategory.CircuitProtection;
        if (Has("connector", "header", "terminal block")) return DigiKeyCategory.ConnectorsInterconnects;
        if (Has("regulator", "converter ic", "microcontroller", "adc", "dac", "serializer", "op amp", "amplifier")) return DigiKeyCategory.IntegratedCircuits;
        if (Has("module") && Has("lte", "cellular", "bluetooth", "wi-fi", "wifi", "lora", "gnss", "gps")) return DigiKeyCategory.RfAndWireless;
        if (Has("sensor", "thermistor", "accelerometer")) return DigiKeyCategory.SensorsTransducers;
        if (Has("lens", "led", "photodiode", "display")) return DigiKeyCategory.Optoelectronics;
        if (Has("board") && Has("layer", "pcb", "strip")) return DigiKeyCategory.PrototypingFabricationProducts;
        if (Has("enclosure", "housing", "case")) return DigiKeyCategory.BoxesEnclosuresRacks;
        if (Has("battery", "cell holder")) return DigiKeyCategory.BatteryProducts;
        if (Has("relay")) return DigiKeyCategory.Relays;
        if (Has("switch")) return DigiKeyCategory.Switches;
        if (Has("screw", "standoff", "nut", "washer")) return DigiKeyCategory.HardwareFastenersAccessories;

        return c switch
        {
            "ic" or "ics" => DigiKeyCategory.IntegratedCircuits,
            "sensor" or "sensors" => DigiKeyCategory.SensorsTransducers,
            "timing" => DigiKeyCategory.CrystalsOscillatorsResonators,
            "connector" or "connectors" => DigiKeyCategory.ConnectorsInterconnects,
            "protection" => DigiKeyCategory.CircuitProtection,
            "optics" => DigiKeyCategory.Optoelectronics,
            "pcb" => DigiKeyCategory.PrototypingFabricationProducts,
            "rf" or "wireless" => DigiKeyCategory.RfAndWireless,
            "mechanical" or "hardware" => DigiKeyCategory.HardwareFastenersAccessories,
            "cable" or "cables" => DigiKeyCategory.CableAssemblies,
            _ => null,
        };
    }
}
