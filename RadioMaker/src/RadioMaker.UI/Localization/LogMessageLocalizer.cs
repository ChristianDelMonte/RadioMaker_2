using System.Text.RegularExpressions;
using RadioMaker.Core.Logging;
using RadioMaker.UI.ViewModels;

namespace RadioMaker.UI.Localization;

/// <summary>Localizes log entries for the UI while leaving the stored log data unchanged.</summary>
internal static class LogMessageLocalizer
{
    private static readonly (string Spanish, string English, string Portuguese)[] Phrases =
    {
        ("No se pudo leer", "Could not read", "Não foi possível ler"),
        ("No se pudo guardar", "Could not save", "Não foi possível salvar"),
        ("No se pudo cargar", "Could not load", "Não foi possível carregar"),
        ("No se pudo iniciar", "Could not start", "Não foi possível iniciar"),
        ("No se pudo detener", "Could not stop", "Não foi possível parar"),
        ("No se pudo reproducir", "Could not play", "Não foi possível reproduzir"),
        ("No se pudo configurar", "Could not configure", "Não foi possível configurar"),
        ("No se pudo aplicar", "Could not apply", "Não foi possível aplicar"),
        ("No se pudo reanudar", "Could not resume", "Não foi possível retomar"),
        ("No se pudo actualizar", "Could not update", "Não foi possível atualizar"),
        ("No se pudo encontrar", "Could not find", "Não foi possível encontrar"),
        ("'{role}'", "'{role}'", "'{role}'"),
        ("denegado en bus", "denied on bus", "negado no barramento"),
        ("expropió bus", "took over bus", "tomou o barramento"),
        ("listo(s) para la presentación", "ready for the demo", "pronto para a demonstração"),
        ("iniciado desde", "started from", "iniciado a partir de"),
        ("Beep de emergencia", "Emergency beep", "Sinal sonoro de emergência"),
        ("pulso(s)", "pulse(s)", "impulso(s)"),
        ("EMERGENCIA ACTIVADA", "EMERGENCY ACTIVATED", "ATIVAÇÃO DE EMERGÊNCIA"),
        ("pista(s) en bus", "track(s) on bus", "via(s) no autocarro"),
        ("cargado correctamente", "loaded successfully", "carregado com sucesso"),
        ("Addons cargados", "Add-ons loaded", "Complementos carregados"),
        ("Anterior solicitado", "Previous requested", "Pedido anterior"),
        ("Archivo no encontrado para boton", "File not found for cart button", "Arquivo não encontrado para o botão do cartucho"),
        ("Archivo no encontrado para item", "File not found for item", "Arquivo não encontrado para o item"),
        ("Audio no encontrado, se salta", "Audio not found, skipping", "Áudio não encontrado, saltando"),
        ("versión:", "version:", "versão:"),
        ("Beep iniciado", "Beep started", "Bip iniciado"),
        ("Bus liberado. Reanudando", "Bus released. Resuming", "Autocarro lançado. Retomando"),
        ("Bus cambiado", "Output bus changed", "Barramento de saída alterado"),
        ("Bus de aire seleccionado", "On-air bus selected", "Autocarro no ar selecionado"),
        ("duración:", "duration:", "duração:"),
        ("Cart expropiado", "Cart taken over", "O cartucho foi retomado"),
        ("Cart reanudado", "Cart resumed", "Retomado o cartucho"),
        ("Cierre de RadioMaker solicitado", "RadioMaker shutdown requested", "O desligamento do RadioMaker foi solicitado"),
        ("Detención solicitada", "Stop requested", "Parar solicitado"),
        ("Detener todo solicitado", "Stop all requested", "Parar todos os pedidos"),
        ("cart(s) activo(s)", "active cart(s)", "cartucho(s) ativo(s)"),
        ("Emergencia detenida por el operador", "Emergency stopped by the operator", "Emergência parada pelo operador"),
        ("Error al abrir RMWave", "Error opening RMWave", "Erro ao abrir o RMWave"),
        ("Error al activar emergencia", "Error activating emergency", "Erro ao ativar a emergência"),
        ("Error al iniciar", "Error starting", "Erro ao iniciar"),
        ("Error al refrescar clima", "Error refreshing weather", "Erro no tempo refrescante"),
        ("Error aplicando ducking", "Error applying ducking", "Erro ao aplicar o pato"),
        ("Error cargando manifest", "Error loading manifest", "Erro ao carregar o manifesto"),
        ("Error en audio", "Error on audio", "Erro no áudio"),
        ("Se salta.", "Skipping.", "A saltar."),
        ("Error crítico durante el arranque", "Critical startup error", "Erro crítico de inicialização"),
        ("Error en Play manual", "Manual Play error", "Erro de reprodução manual"),
        ("Error en watchdog", "Watchdog error", "Erro do cão de guarda"),
        ("Error enumerando", "Error enumerating", "Erro ao enumerar"),
        ("Escaneando", "Scanning", "Digitalizando"),
        ("Escaneo de", "Scan of", "Varredura de"),
        ("candidato(s)", "candidate(s)", "candidato(s)"),
        ("válidas", "valid", "válido"),
        ("ilegible(s)", "unreadable", "ilegível"),
        ("FADE activado", "FADE enabled", "FADE habilitado"),
        ("FADE desactivado", "FADE disabled", "FADE desabilitado"),
        ("Duración", "Duration", "Duração"),
        ("Fallo el fade-out", "Fade-out failed", "Falha na desativação"),
        ("Fallo la inicialización de BASS", "BASS initialization failed", "A inicialização do BASS falhou"),
        ("Fin de pista", "Track ended", "Faixa terminada"),
        ("Fin de reproducción del botón", "Cart button playback ended", "A reprodução do botão de cartucho terminou"),
        ("Fin de reproducción programada", "Scheduled playback ended", "A reprodução agendada terminou"),
        ("Generadas", "Generated", "Gerado"),
        ("válidos", "valid", "válido"),
        ("Inicio de RadioMaker", "RadioMaker started", "Iniciado o RadioMaker"),
        ("Inicio recortado", "Trimmed start", "Início aparado"),
        ("Fin:", "End:", "Fim:"),
        ("Intento de reproducir botón sin archivo asignado", "Attempted to play a cart button with no file assigned", "Tentativa de reproduzir um botão de cartucho sem nenhum arquivo atribuído"),
        ("Item", "Item", "Item"),
        ("no tiene archivo asignado", "has no file assigned", "não tem nenhum arquivo atribuído"),
        ("rechazado", "rejected", "rejeitado"),
        ("ocupado por mayor prioridad", "occupied by a higher-priority item", "ocupado por um item de prioridade superior"),
        ("terminará la pista actual y cederá el aire", "will finish the current track and hand over on-air control", "terminará a pista atual e entregará o controle no ar"),
        ("cancelada por timeout", "cancelled after timeout", "cancelado após o tempo- limite"),
        ("cancelada por timeout", "cancelled after timeout", "cancelado após o tempo- limite"),
        ("finalizada", "finished", "terminado"),
        ("iniciada", "started", "iniciado"),
        ("interrumpida por", "interrupted by", "interrompidas por"),
        ("Locución solicitada pero RMVoice no está disponible", "Voice announcement requested but RMVoice is unavailable", "Anúncio de voz solicitado, mas RMvoice não está disponível"),
        ("Se saltea.", "Skipping.", "A saltar."),
        ("Manifest no encontrado", "Manifest not found", "Manifesto não encontrado"),
        ("Ningún audio válido en el manifest", "No valid audio in the manifest", "Nenhum áudio válido no manifesto"),
        ("No existe el archivo solicitado", "Requested file does not exist", "O arquivo solicitado não existe"),
        ("No se pudieron guardar las políticas de exclusividad", "Could not save exclusivity policies", "Não foi possível salvar as políticas de exclusividade"),
        ("No se pudo consultar el archivo", "Could not query file", "Não foi possível pesquisar o arquivo"),
        ("No se pudo crear stream de beep", "Could not create beep stream", "Não foi possível criar o fluxo de beep"),
        ("No se pudo inicializar RMVoice", "Could not initialize RMVoice", "Não foi possível inicializar o RMvoice"),
        ("No se pudo refrescar el clima", "Could not refresh weather", "Não foi possível atualizar o tempo"),
        ("No se pudo reproducir", "Could not play", "Não foi possível reproduzir"),
        ("no hay bus de salida seleccionado", "no output bus is selected", "nenhum barramento de saída está selecionado"),
        ("No se pudo restaurar el workspace", "Could not restore the workspace", "Não foi possível restaurar o espaço de trabalho"),
        ("No se puede reproducir", "Cannot play", "Não é possível reproduzir"),
        ("pista(s) agregada(s)", "track(s) added", "faixa( s) adicionada( s)"),
        ("relajando reglas de variedad", "relaxing variety rules", "regras de variedade relaxantes"),
        ("Pausa solicitada", "Pause requested", "Pausa solicitada"),
        ("Play manual iniciado", "Manual Play started", "A reprodução manual foi iniciada"),
        ("playlist de emergencia terminó inesperadamente", "Emergency playlist ended unexpectedly", "A playlist de emergência terminou inesperadamente"),
        ("Watchdog re-armado", "Watchdog re-armed", "Cão de guarda rearmado"),
        ("Playlist expropiada", "Playlist taken over", "Playlist tomada sobre"),
        ("Playlist reanudada", "Playlist resumed", "Playlist retomada"),
        ("Reanudación solicitada", "Resume requested", "Retomar solicitado"),
        ("Reproducción rechazada", "Playback rejected", "Reproduzir rejeitado"),
        ("Reproduciendo", "Playing", "Reproduzindo"),
        ("entre pistas de", "between tracks in", "entre faixas em"),
        ("en device", "on device", "no dispositivo"),
        ("perfil(es) de voz", "voice profile(s)", "perfil(s) de voz"),
        ("no pudo reproducir", "could not play", "não foi possível jogar"),
        ("Scheduler expropiado", "Scheduler taken over", "Programador tomado a cargo"),
        ("Sin canales activos en el bus", "No active channels on bus", "Sem canais ativos no autocarro"),
        ("ruta vacía", "empty path", "caminho vazio"),
        ("Vista previa detenida", "Preview stopped", "Antevisão parada"),
        ("ventana principal lista", "main window ready", "janela principal pronta"),
        ("Error al inicializar", "Error initializing", "Erro ao inicializar"),
        ("Error al iniciar", "Error starting", "Erro ao iniciar"),
        ("Error al detener", "Error stopping", "Erro ao parar"),
        ("Error al reproducir", "Error playing", "Erro ao reproduzir"),
        ("Error al cargar", "Error loading", "Erro ao carregar"),
        ("Error al guardar", "Error saving", "Erro ao gravar"),
        ("Error al exportar", "Error exporting", "Erro ao exportar"),
        ("Error al aplicar", "Error applying", "Erro ao aplicar"),
        ("Error al analizar", "Error analyzing", "Erro ao analisar"),
        ("Error en ", "Error in ", "Erro em "),
        ("Error durante ", "Error during ", "Erro durante "),
        ("Advertencia: ", "Warning: ", "Aviso: "),
        ("Pausa solicitada", "Pause requested", "Pausa solicitada"),
        ("Reanudación solicitada", "Resume requested", "Retomar solicitado"),
        ("Detener todo solicitado", "Stop all requested", "Parar todos os pedidos"),
        ("Detener solicitado", "Stop requested", "Parar solicitado"),
        ("Siguiente solicitado", "Next requested", "Pedido seguinte"),
        ("Anterior solicitado", "Previous requested", "Pedido anterior"),
        ("Reproduciendo", "Playing", "Reproduzindo"),
        ("Reanudando", "Resuming", "Retomando"),
        ("Iniciando", "Starting", "Iniciando"),
        ("Inicializando", "Initializing", "Inicializando"),
        ("Guardando", "Saving", "Salvando"),
        ("Cargando", "Loading", "Carregando"),
        ("Detenido", "Stopped", "Parado"),
        ("Detenida", "Stopped", "Parado"),
        ("iniciado", "started", "iniciado"),
        ("iniciada", "started", "iniciado"),
        ("finalizado", "finished", "terminado"),
        ("finalizada", "finished", "terminado"),
        ("reproducción", "playback", "reprodução"),
        ("Reproducción", "Playback", "Reproduzir"),
        ("reproducir", "play", "jogar"),
        ("reanudar", "resume", "retomar"),
        ("configuración", "settings", "configurações"),
        ("configuración", "settings", "configurações"),
        ("dispositivo", "device", "dispositivo"),
        ("archivo", "file", "arquivo"),
        ("archivos", "files", "arquivos"),
        ("pistas", "tracks", "faixas"),
        ("pista", "track", "faixa"),
        ("carpeta", "folder", "pasta"),
        ("carpetas", "folders", "pastas"),
        ("seleccionado", "selected", "selecionado"),
        ("seleccionada", "selected", "selecionado"),
        ("desactivado", "disabled", "desabilitado"),
        ("activado", "enabled", "habilitado"),
        ("encontrado", "found", "encontrado"),
        ("encontrada", "found", "encontrado"),
        ("pendientes", "pending", "pendente"),
        ("pendiente", "pending", "pendente"),
        ("duración", "duration", "duração"),
        ("reemplazada", "replaced", "substituído"),
        ("reemplazado", "replaced", "substituído"),
        ("bus de salida", "output bus", "barra de saída"),
        ("Motor de audio", "Audio engine", "Motor de áudio"),
        ("motor de audio", "audio engine", "motor de áudio"),
        ("Scheduler detenido.", "Scheduler stopped.", "O agendador parou."),
        ("Scheduler iniciado.", "Scheduler started.", "O agendador começou."),
        ("Estado de disparos reiniciado.", "Trigger state reset.", "Reiniciar o estado do gatilho."),
        ("PLAYLIST", "PLAYLIST", "PLAYLIST"),
        ("ENCADENADORES", "CHAINERS", "ENCADENADORES"),
        ("TANDA", "SEQUENCE", "SEQUÊNCIA"),
    };

    private static readonly IReadOnlyDictionary<string, string> PortuguesePhrases = Phrases
        .DistinctBy(phrase => phrase.Spanish)
        .ToDictionary(phrase => phrase.Spanish, phrase => phrase.Portuguese, StringComparer.Ordinal);

    private static readonly Regex PortuguesePhrasePattern = new(
        string.Join("|", PortuguesePhrases.Keys.Select(Regex.Escape)));

    public static LogEntry Localize(LogEntry entry)
    {
        var language = LocalizationService.CurrentLanguage;
        if (language == "es") return entry;
        var portuguese = language == "pt-BR";

        var message = SchedulerPanelViewModel.LocalizeLogMessage(entry.Message);
        if (!portuguese || message == entry.Message)
            message = TranslateMessage(message, portuguese);
        return entry with
        {
            Category = TranslateCategory(entry.Category, portuguese),
            Message = message
        };
    }

    private static string TranslateCategory(string category, bool portuguese) => category switch
    {
        "ADDON-LAUNCHER" => portuguese ? "ABERTURA DE COMPLEMENTOS" : "ADD-ON LAUNCHER",
        "APP SHUTDOWN" => portuguese ? "ENCERRAMENTO DO APLICATIVO" : "APP SHUTDOWN",
        "APP UNHANDLED" => portuguese ? "ERRO NÃO TRATADO" : "UNHANDLED APP ERROR",
        "AUDIO LIBRARY" => portuguese ? "BIBLIOTECA DE ÁUDIO" : "AUDIO LIBRARY",
        "AUTODJ" => "AUTODJ",
        "CART" or "CART CONFIG" or "CART CONTROL" or "CART PLAY" or "CART ROUTING" => portuguese ? "CARTUCHEIRA" : "CARTS",
        "CROSSFADE" => "CROSSFADE",
        "DEMO" => "DEMO",
        "EMERGENCY" => portuguese ? "EMERGÊNCIA" : "EMERGENCY",
        "ENCADENADORES" => portuguese ? "ENCADENADORES" : "CHAINERS",
        "EXCLUSIVITY" => portuguese ? "EXCLUSIVIDADE" : "EXCLUSIVITY",
        "FILE MANAGER PLAY" => portuguese ? "REPRODUÇÃO DO GERENCIADOR DE ARQUIVOS" : "FILE MANAGER PLAYBACK",
        "LOCUTION" or "LOCUTION-PANEL" => portuguese ? "LOCUÇÕES" : "VOICE ANNOUNCEMENTS",
        "PLAYLIST" or "PLAYLIST CONFIG" or "PLAYLIST CONTROL" or "PLAYLIST PLAY" or "PLAYLIST ROUTING" or "PLAYLIST-GEN" or "PLAYLIST-MANUAL" => "PLAYLIST",
        "PLUGINS" => "PLUGINS",
        "RMWAVE-LAUNCHER" => portuguese ? "ABERTURA DO RMWAVE" : "RMWAVE LAUNCHER",
        "SCHEDULER CONFIG" or "SCHEDULER PLAY" => portuguese ? "AGENDADOR" : "SCHEDULER",
        "SETTINGS APPEARANCE" => portuguese ? "CONFIGURAÇÕES: APARÊNCIA" : "SETTINGS: APPEARANCE",
        "SETTINGS DUCKING" => portuguese ? "CONFIGURAÇÕES: DUCKING" : "SETTINGS: DUCKING",
        "SETTINGS EMERGENCY" => portuguese ? "CONFIGURAÇÕES: EMERGÊNCIA" : "SETTINGS: EMERGENCY",
        "SETTINGS EXCLUSIVITY" => portuguese ? "CONFIGURAÇÕES: EXCLUSIVIDADE" : "SETTINGS: EXCLUSIVITY",
        "SETTINGS FADE" => portuguese ? "CONFIGURAÇÕES: FADE" : "SETTINGS: FADE",
        "SETTINGS LOCUTION" => portuguese ? "CONFIGURAÇÕES: LOCUÇÕES" : "SETTINGS: VOICE ANNOUNCEMENTS",
        "SETTINGS ROUTING" => portuguese ? "CONFIGURAÇÕES: ROTEAMENTO" : "SETTINGS: ROUTING",
        "SETTINGS VOLUME" => portuguese ? "CONFIGURAÇÕES: VOLUME" : "SETTINGS: VOLUME",
        "Splash" => portuguese ? "TELA DE ABERTURA" : "SPLASH SCREEN",
        "TASK UNOBSERVED" => portuguese ? "TAREFA NÃO OBSERVADA" : "UNOBSERVED TASK",
        "TRIM-END" => portuguese ? "RECORTE FINAL" : "END TRIM",
        "TRIM" => portuguese ? "RECORTE" : "TRIM",
        "TANDA" => portuguese ? "SEQUÊNCIA" : "SEQUENCE",
        "PLAYER MANUAL" => portuguese ? "REPRODUTOR MANUAL" : "MANUAL PLAYER",
        _ => category
    };

    private static string TranslateMessage(string message, bool portuguese)
    {
        if (string.IsNullOrWhiteSpace(message)) return message;

        // Leave quoted names, file paths, and exception details intact.
        var parts = Regex.Split(message, "('[^']*'|\"[^\"]*\")");
        for (var i = 0; i < parts.Length; i += 2)
        {
            if (portuguese)
                parts[i] = PortuguesePhrasePattern.Replace(parts[i], match => PortuguesePhrases[match.Value]);
            else
                foreach (var (spanish, english, _) in Phrases)
                    parts[i] = parts[i].Replace(spanish, english, StringComparison.Ordinal);
        }

        return string.Concat(parts);
    }
}
