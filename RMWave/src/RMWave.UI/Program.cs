using Avalonia;
using ManagedBass;
using RMWave.Core.Audio;
using RMWave.Core.Models;
using RMWave.UI.Localization;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.IO;
using System.Text;

namespace RMWave.UI;

class Program
{
    [STAThread]
    public static async Task Main(string[] args)
    {
        try { Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false); }
        catch { }

        // ===== INTEGRACIÓN CON RADIOMAKER =====
        // Precargar DLLs nativas de BASS antes de cualquier código que las use.
        // El loader sube directorios para encontrar "runtimes/{rid}/native/"
        // en la raíz de RadioMaker cuando corremos desde Addons/RMWave/.
        NativeLibraryLoader.EnsureLoaded();
        WaveLocalizationService.Initialize();

        PrintBanner();

        // Filtrar flags de integración que agrega el host (ej: RadioMaker).
        var effectiveArgs = FilterInformativeFlags(args);

        // Detectar --open-file <path>: abrir ese archivo en la UI al arrancar.
        // También aceptamos un .rmw suelto como primer argumento (double-click
        // desde el explorador de Windows).
        StartupFilePath = ExtractStartupFilePath(effectiveArgs, out var remainingArgs);

        if (remainingArgs.Count > 0)
        {
            await RunCliAsync(remainingArgs.ToArray());
        }
        else
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
    }

    /// <summary>
    /// Ruta de un .rmw que debe abrirse en la UI al arrancar (o null).
    /// La consume MainWindow en su evento Opened.
    /// </summary>
    public static string? StartupFilePath { get; private set; }

    private static readonly HashSet<string> InformativeFlags =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "--from-radiomaker",
            "--from-host",
        };

    private static List<string> FilterInformativeFlags(string[] args)
    {
        var result = new List<string>(args.Length);
        foreach (var arg in args)
        {
            if (InformativeFlags.Contains(arg))
                continue;
            result.Add(arg);
        }
        return result;
    }

    /// <summary>
    /// Extrae la ruta a abrir desde los argumentos. Acepta dos formas:
    ///   --open-file "X.rmw"     (forma explícita)
    ///   "X.rmw"                 (primer arg con extensión .rmw)
    /// Los args consumidos NO van al listado de "remainingArgs".
    /// </summary>
    private static string? ExtractStartupFilePath(
        List<string> args,
        out List<string> remainingArgs)
    {
        remainingArgs = new List<string>(args.Count);
        string? startupFile = null;

        for (int i = 0; i < args.Count; i++)
        {
            var arg = args[i];

            if (string.Equals(arg, "--open-file", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Count)
                {
                    startupFile = args[i + 1];
                    i++; // saltar el path
                }
                continue;
            }

            // Primer arg suelto que apunte a un .rmw existente ? abrir en UI.
            if (startupFile is null &&
                arg.EndsWith(".rmw", StringComparison.OrdinalIgnoreCase) &&
                File.Exists(arg))
            {
                startupFile = arg;
                continue;
            }

            remainingArgs.Add(arg);
        }

        return startupFile;
    }

    // ==========================================
    // BANNER
    // ==========================================

    private static void PrintBanner()
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            var version = assembly.GetName().Version;
            var buildDate = System.IO.File.GetLastWriteTime(assembly.Location);

            string versionStr = version != null
                ? $"{version.Major}.{version.Minor:D2}.{version.Build:D2}"
                : "1.00.00";

            Console.WriteLine("***************************************************");
            Console.WriteLine("** RadioMaker Wave Editor.");
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.Version", versionStr, buildDate));
            Console.WriteLine("---------------------------------------------------");
            Console.WriteLine();
        }
        catch
        {
            Console.WriteLine("***************************************************");
            Console.WriteLine("** RadioMaker Wave Editor.");
            Console.WriteLine("---------------------------------------------------");
            Console.WriteLine();
        }
    }

    private static string BoolLabel(bool value) =>
        value ? WaveLocalizationService.GetString("Loc.RMWave.Cli.Yes") : WaveLocalizationService.GetString("Loc.RMWave.Cli.No");

    // ==========================================
    // MODO CLI
    // ==========================================

    private static async Task RunCliAsync(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return;
        }

        // El primer argumento es el comando (con o sin prefijo -).
        string command = args[0].ToLower().TrimStart('-');

        switch (command)
        {
            case "reproducir":
            case "play":
                {
                    if (args.Length < 2)
                    {
                        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.ProjectRequired"));
                        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.PlayUsage"));
                        return;
                    }

                    string filePath = args[1];
                    string? deviceName = null;
                    bool silent = false;

                    // Parsear flags opcionales.
                    for (int i = 2; i < args.Length; i++)
                    {
                        string flag = args[i].ToLower().TrimStart('-');

                        if (flag == "silent" || flag == "silencio")
                        {
                            silent = true;
                        }
                        else if (flag == "dispositivo" || flag == "device")
                        {
                            // El siguiente argumento es el nombre del dispositivo.
                            if (i + 1 < args.Length)
                            {
                                i++;
                                deviceName = args[i];
                            }
                            else
                            {
                                Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.DeviceRequired"));
                                Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.DeviceUsage"));
                                return;
                            }
                        }
                    }

                    await PlayProjectAsync(filePath, deviceName, silent);
                    break;
                }

            case "exportar":
            case "export":
                {
                    if (args.Length < 3)
                    {
                        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.ExportFilesRequired"));
                        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.ExportUsage"));
                        return;
                    }

                    await ExportProjectAsync(args[1], args[2]);
                    break;
                }

            case "info":
                {
                    if (args.Length < 2)
                    {
                        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.ProjectRequired"));
                        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.InfoUsage"));
                        return;
                    }

                    ShowProjectInfo(args[1]);
                    break;
                }

            case "listarmarcadores":
            case "listmarkers":
                {
                    if (args.Length < 2)
                    {
                        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.ListMarkersUsage"));
                        return;
                    }
                    ListMarkers(args[1]);
                    break;
                }

            case "reproducirmarcador":
            case "playmarker":
                {
                    if (args.Length < 3)
                    {
                        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.PlayMarkerUsage"));
                        return;
                    }
                    var (devName, isSilent) = ParsePlaybackFlags(args, 3);
                    await PlayMarkerAsync(args[1], args[2], devName, isSilent);
                    break;
                }

            case "reproducirrango":
            case "playrange":
                {
                    if (args.Length < 4)
                    {
                        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.PlayRangeUsage"));
                        return;
                    }
                    if (!ParseCliTime(args[2], out double rangeStart) || !ParseCliTime(args[3], out double rangeEnd))
                    {
                        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.InvalidTime"));
                        return;
                    }
                    var (devName, isSilent) = ParsePlaybackFlags(args, 4);
                    await PlayRangeAsync(args[1], rangeStart, rangeEnd, devName, isSilent);
                    break;
                }

            case "importarmarcadores":
            case "importmarkers":
                {
                    if (args.Length < 3)
                    {
                        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.ImportMarkersUsage"));
                        return;
                    }
                    string outputPath = args.Length >= 4 ? args[3] : args[1];
                    ImportMarkersCli(args[1], args[2], outputPath);
                    break;
                }

            default:
                Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.UnknownCommand", args[0]));
                Console.WriteLine();
                PrintUsage();
                break;
        }
    }

    private static void PrintUsage()
    {
        Console.WriteLine("RMWave - RadioMaker Wave Editor");
        Console.WriteLine();
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.GeneralUsage"));
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.OpenGui"));
        Console.WriteLine();
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.Playback"));
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.PlayHelp"));
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.PlayMarkerHelp"));
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.PlayRangeHelp"));
        Console.WriteLine();
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.Markers"));
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.ListMarkersHelp"));
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.ImportMarkersHelp"));
        Console.WriteLine();
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.Export"));
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.ExportHelp"));
        Console.WriteLine();
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.Info"));
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.InfoHelp"));
        Console.WriteLine();
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.Options"));
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.DeviceHelp"));
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.SilentHelp"));
        Console.WriteLine();
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.TimeFormats"));
        Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.CancelPlayback"));
    }

    // ==========================================
    // REPRODUCIR
    // ==========================================

    private static async Task PlayProjectAsync(string filePath, string? deviceName, bool silent)
    {
        if (!System.IO.File.Exists(filePath))
        {
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.FileMissing", filePath));
            return;
        }

        var project = LoadProjectFromFile(filePath);
        if (project == null) return;

        if (!silent)
        {
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.Playing", System.IO.Path.GetFileName(filePath)));
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.Duration", FormatDuration(project.Duration)));
        }

        await PlaySegmentAsync(project, 0, project.Duration, deviceName, silent);
    }

    // ==========================================
    // EXPORTAR
    // ==========================================

    private static async Task ExportProjectAsync(string filePath, string outputPath)
    {
        if (!System.IO.File.Exists(filePath))
        {
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.FileMissing", filePath));
            return;
        }

        try
        {
            var project = LoadProjectFromFile(filePath);
            if (project == null) return;

            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.ProjectLoaded", project.Tracks.Count, FormatDuration(project.Duration)));
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.ExportDestination", outputPath));

            using var engine = new TimelinePlayer(ownsBass: true);

            if (!engine.Init())
            {
                Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.EngineError"));
                return;
            }

            engine.LoadProject(project);

            var extension = System.IO.Path.GetExtension(outputPath).ToLower();

            if (extension == ".mp3")
            {
                await engine.RenderToMp3Async(
                    outputPath,
                    progress => Console.Write(WaveLocalizationService.Format("Loc.RMWave.Cli.ExportMp3Progress", progress * 100)),
                    status => Console.WriteLine($"\n  {WaveLocalizationService.TranslateExportStatus(status)}"));
            }
            else
            {
                await engine.RenderToFileAsync(
                    outputPath,
                    progress => Console.Write(WaveLocalizationService.Format("Loc.RMWave.Cli.ExportWavProgress", progress * 100)),
                    status => Console.WriteLine($"\n  {WaveLocalizationService.TranslateExportStatus(status)}"));
            }

            Console.WriteLine();
            Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.ExportCompleted"));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }

    // ==========================================
    // INFO
    // ==========================================

    private static void ShowProjectInfo(string filePath)
    {
        if (!System.IO.File.Exists(filePath))
        {
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.FileMissing", filePath));
            return;
        }

        try
        {
            var project = LoadProjectFromFile(filePath);
            if (project == null) return;

            Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.ProjectInfo"));
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.TrackCount", project.Tracks.Count));
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.ProjectDuration", FormatDuration(project.Duration)));
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.SampleRate", project.SampleRate));
            Console.WriteLine();

            int totalClips = 0;

            foreach (var track in project.Tracks)
            {
                totalClips += track.Clips.Count;

                Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.Track", track.Name));
                Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.TrackControls", track.Volume, track.Pan, BoolLabel(track.Mute), BoolLabel(track.Solo)));
                Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.TrackRows", track.RowCount, track.Clips.Count));

                foreach (var clip in track.Clips)
                {
                    Console.WriteLine($"      [{clip.Row}] {clip.Name}");
                    Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.ClipTimes", clip.StartTime, clip.Duration, clip.SourceOffset));
                    Console.WriteLine($"          Gain: {clip.Gain:F2}  |  Fade In: {clip.FadeIn:F2}s  |  Fade Out: {clip.FadeOut:F2}s");
                }

                Console.WriteLine();
            }

            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.TotalClips", totalClips));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }

    // ==========================================
    // CARGA DE PROYECTO
    // ==========================================

    private static Project? LoadProjectFromFile(string filePath)
    {
        try
        {
            var json = System.IO.File.ReadAllText(filePath);
            var project = System.Text.Json.JsonSerializer.Deserialize<Project>(json);

            if (project == null)
            {
                Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.DeserializeError"));
                return null;
            }

            int missingFiles = 0;
            foreach (var track in project.Tracks)
            {
                foreach (var clip in track.Clips)
                {
                    if (!System.IO.File.Exists(clip.FilePath))
                    {
                        Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.FileMissingWarning", clip.FilePath));
                        missingFiles++;
                    }
                }
            }

            if (missingFiles > 0)
            {
                Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.MissingAudioCount", missingFiles));
            }

            return project;
        }
        catch (Exception ex)
        {
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.LoadError", ex.Message));
            return null;
        }
    }

    // ==========================================
    // LISTAR MARCADORES
    // ==========================================

    private static void ListMarkers(string filePath)
    {
        var project = LoadProjectFromFile(filePath);
        if (project == null) return;

        if (project.Markers.Count == 0)
        {
            Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.NoMarkers"));
            return;
        }

        Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.ProjectMarkers", project.Markers.Count));
        Console.WriteLine();

        var ordered = project.Markers.OrderBy(m => m.Time).ToList();
        for (int i = 0; i < ordered.Count; i++)
        {
            var m = ordered[i];
            double nextTime = (i + 1 < ordered.Count) ? ordered[i + 1].Time : project.Duration;
            double segDuration = Math.Max(0, nextTime - m.Time);

            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.MarkerRow", i + 1, m.Name, FormatDuration(m.Time), FormatDuration(segDuration)));
        }
    }

    // ==========================================
    // REPRODUCIR MARCADOR
    // ==========================================

    private static async Task PlayMarkerAsync(string filePath, string markerName, string? deviceName, bool silent)
    {
        var project = LoadProjectFromFile(filePath);
        if (project == null) return;

        // Buscar el marcador por nombre (sin distinguir mayúsculas/minúsculas).
        var marker = project.Markers.FirstOrDefault(m =>
            string.Equals(m.Name.Trim(), markerName.Trim(), StringComparison.OrdinalIgnoreCase));

        if (marker == null)
        {
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.MarkerMissing", markerName));
            if (project.Markers.Count > 0)
            {
                Console.WriteLine();
                Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.AvailableMarkers"));
                foreach (var m in project.Markers.OrderBy(x => x.Time))
                    Console.WriteLine($"  {m.Name}  ({FormatDuration(m.Time)})");
            }
            return;
        }

        // El segmento va desde este marcador hasta el siguiente (o hasta el fin).
        var nextMarker = project.Markers
            .Where(m => m.Time > marker.Time)
            .OrderBy(m => m.Time)
            .FirstOrDefault();

        double startTime = marker.Time;
        double endTime = nextMarker != null ? nextMarker.Time : project.Duration;

        if (!silent)
        {
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.PlayingMarker", marker.Name));
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.FromTo", FormatDuration(startTime), FormatDuration(endTime)));
        }

        await PlaySegmentAsync(project, startTime, endTime, deviceName, silent);
    }

    // ==========================================
    // REPRODUCIR RANGO
    // ==========================================

    private static async Task PlayRangeAsync(string filePath, double startTime, double endTime, string? deviceName, bool silent)
    {
        var project = LoadProjectFromFile(filePath);
        if (project == null) return;

        if (endTime <= startTime)
        {
            Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.InvalidRange"));
            return;
        }

        if (!silent)
        {
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.PlayingRange", FormatDuration(startTime), FormatDuration(endTime)));
        }

        await PlaySegmentAsync(project, startTime, endTime, deviceName, silent);
    }

    // ==========================================
    // REPRODUCIR SEGMENTO (helper compartido)
    // ==========================================

    private static async Task PlaySegmentAsync(Project project, double startTime, double endTime, string? deviceName, bool silent)
    {
        using var engine = new TimelinePlayer(ownsBass: true);

        if (!engine.Init())
        {
            Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.EngineError"));
            return;
        }

        if (deviceName != null)
        {
            int deviceId = FindDeviceByName(deviceName);
            if (deviceId >= 0)
                engine.SetDevice(deviceId);
            else if (!silent)
                Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.DeviceFallback", deviceName));
        }

        engine.LoadProject(project);

        // Limitar el fin al rango del proyecto.
        if (endTime <= 0 || endTime > project.Duration)
            endTime = project.Duration;

        // Posicionar en el inicio del segmento.
        if (startTime > 0.05)
            engine.Seek(startTime);

        if (!engine.Play())
        {
            Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.PlaybackError"));
            return;
        }

        while (engine.IsPlaying)
        {
            var position = engine.GetPositionSeconds();

            // Fin del segmento.
            if (position >= endTime - 0.05)
            {
                engine.Stop();
                break;
            }

            if (!silent)
                Console.Write(WaveLocalizationService.Format("Loc.RMWave.Cli.Elapsed", FormatDuration(position)));

            if (Console.KeyAvailable)
            {
                var key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Escape)
                {
                    engine.Stop();
                    if (!silent) Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.Cancelled"));
                    return;
                }
            }

            await Task.Delay(50);
        }

        if (!silent)
            Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.PlaybackFinished"));
    }

    // ==========================================
    // IMPORTAR MARCADORES (por lote)
    // ==========================================

    private static void ImportMarkersCli(string projectPath, string regionFilePath, string outputPath)
    {
        if (!System.IO.File.Exists(projectPath))
        {
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.ProjectMissing", projectPath));
            return;
        }
        if (!System.IO.File.Exists(regionFilePath))
        {
            Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.RegionFileMissing", regionFilePath));
            return;
        }

        var project = LoadProjectFromFile(projectPath);
        if (project == null) return;

        var regions = ParseRegionFileCli(regionFilePath);
        if (regions.Count == 0)
        {
            Console.WriteLine(WaveLocalizationService.GetString("Loc.RMWave.Cli.NoValidRegions"));
            return;
        }

        int added = 0;
        foreach (var region in regions)
        {
            var name = string.IsNullOrWhiteSpace(region.Id)
                ? $"Reg {added:00}"
                : region.Id;

            project.Markers.Add(new TimelineMarker
            {
                Name = name,
                Time = region.Start
            });
            added++;
        }

        // Guardar el proyecto.
        var options = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
        var json = System.Text.Json.JsonSerializer.Serialize(project, options);
        System.IO.File.WriteAllText(outputPath, json);

        Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.MarkersImported", added, System.IO.Path.GetFileName(regionFilePath)));
        Console.WriteLine(WaveLocalizationService.Format("Loc.RMWave.Cli.ProjectSaved", outputPath));
    }

    // ==========================================
    // PARSEO DE TIEMPOS Y REGIONES
    // ==========================================

    /// <summary>
    /// Interpreta tiempos como "90", "1:30", "0:01:30" o "1:30.5".
    /// </summary>
    private static bool ParseCliTime(string text, out double seconds)
    {
        seconds = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        text = text.Trim().TrimEnd('s');

        // Número simple (segundos).
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var plain))
        {
            seconds = Math.Max(0, plain);
            return true;
        }

        // Formato con dos puntos: mm:ss o hh:mm:ss.
        var parts = text.Split(':');
        double result = 0;
        foreach (var part in parts)
        {
            if (double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var val))
                result = result * 60 + val;
            else
                return false;
        }

        seconds = Math.Max(0, result);
        return true;
    }

    /// <summary>
    /// Interpreta un archivo de tabla de regiones (formato start_region_table).
    /// </summary>
    private static List<(double Start, double End, string Id)> ParseRegionFileCli(string path)
    {
        var regions = new List<(double Start, double End, string Id)>();
        var lines = System.IO.File.ReadAllLines(path);

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line)) continue;
            if (line.StartsWith("start_region_table", StringComparison.OrdinalIgnoreCase)) continue;
            if (line.StartsWith("end_region_table", StringComparison.OrdinalIgnoreCase)) continue;
            if (line.StartsWith("#") || line.StartsWith("//")) continue;

            var parts = line.Split(new[] { ' ', '\t', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;

            if (!ParseCliTime(parts[0], out double start)) continue;
            if (!ParseCliTime(parts[1], out double end)) continue;

            string id = parts.Length >= 3 ? parts[2] : "";
            regions.Add((start, end, id));
        }

        return regions;
    }

    // ==========================================
    // UTILIDADES
    // ==========================================

    private static int FindDeviceByName(string deviceName)
    {
        int count = Bass.DeviceCount;
        for (int i = 0; i < count; i++)
        {
            if (Bass.GetDeviceInfo(i, out var info))
            {
                if (info.IsEnabled && !info.IsLoopback)
                {
                    if (info.Name != null &&
                        info.Name.Contains(deviceName, StringComparison.OrdinalIgnoreCase))
                    {
                        return i;
                    }
                }
            }
        }
        return -1;
    }

    private static string FormatDuration(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0)
            seconds = 0;

        var ts = TimeSpan.FromSeconds(seconds);
        return ts.ToString(@"hh\:mm\:ss");
    }

    private static (string? DeviceName, bool Silent) ParsePlaybackFlags(string[] args, int startIndex)
    {
        string? deviceName = null;
        bool silent = false;

        for (int i = startIndex; i < args.Length; i++)
        {
            string flag = args[i].ToLower().TrimStart('-');

            if (flag == "silent" || flag == "silencio")
            {
                silent = true;
            }
            else if (flag == "dispositivo" || flag == "device")
            {
                if (i + 1 < args.Length)
                {
                    i++;
                    deviceName = args[i];
                }
            }
        }

        return (deviceName, silent);
    }

    // ==========================================
    // INTERFAZ GRAFICA
    // ==========================================

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
}
