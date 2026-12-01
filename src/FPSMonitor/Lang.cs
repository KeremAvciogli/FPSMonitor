using System.ComponentModel;
using System.Globalization;

namespace FPSMonitor;

/// <summary>
/// UI translations. XAML binds to the indexer ({Binding [Key], Source={x:Static local:Lang.Current}}),
/// so changing the language updates every open window at once.
/// </summary>
public sealed class Lang : INotifyPropertyChanged
{
    /// <summary>Order matches the columns of the table below.</summary>
    public static readonly (string Code, string Name)[] Languages =
    [
        ("en", "English"), ("tr", "Türkçe"), ("de", "Deutsch"), ("es", "Español"), ("fr", "Français"),
        ("it", "Italiano"), ("pt", "Português"), ("ru", "Русский"), ("zh", "中文"), ("ja", "日本語"),
    ];

    public static Lang Current { get; } = new();

    int index;
    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action? Changed;

    public string Code => Languages[index].Code;
    public int Index => index;

    public string this[string key] => Text.TryGetValue(key, out var row) ? row[index] : key;

    public static string Get(string key, params object[] args) => string.Format(Current[key], args);

    public void Set(string? code)
    {
        index = Math.Max(0, Array.FindIndex(Languages, l => l.Code == code));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        Changed?.Invoke();
    }

    /// <summary>Windows display language if we have it, otherwise English.</summary>
    public static string Detect(CultureInfo? culture = null)
    {
        var code = (culture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName;
        return Languages.Any(l => l.Code == code) ? code : "en";
    }

    // Columns: en, tr, de, es, fr, it, pt, ru, zh, ja
    public static readonly Dictionary<string, string[]> Text = new()
    {
        ["Status_Waiting"] = [
            "Waiting for a game. The overlay appears by itself when a game starts.",
            "Oyun bekleniyor. Oyun açılınca overlay kendiliğinden görünür.",
            "Warte auf ein Spiel. Das Overlay erscheint automatisch, sobald ein Spiel startet.",
            "Esperando un juego. El overlay aparece solo cuando se inicia un juego.",
            "En attente d'un jeu. L'overlay apparaît automatiquement au lancement d'un jeu.",
            "In attesa di un gioco. L'overlay appare da solo quando parte un gioco.",
            "Aguardando um jogo. O overlay aparece sozinho quando um jogo começa.",
            "Ожидание игры. Оверлей появится сам, когда игра запустится.",
            "等待游戏。游戏启动时叠加层会自动显示。",
            "ゲームを待機中。ゲームが起動するとオーバーレイが自動で表示されます。"],
        ["Status_InGame"] = [
            "In game: {0}, {1} FPS", "Oyunda: {0}, {1} FPS", "Im Spiel: {0}, {1} FPS", "En juego: {0}, {1} FPS",
            "En jeu : {0}, {1} FPS", "In gioco: {0}, {1} FPS", "Em jogo: {0}, {1} FPS", "В игре: {0}, {1} FPS",
            "游戏中：{0}，{1} FPS", "ゲーム中: {0}、{1} FPS"],
        ["Status_InGameNoFps"] = [
            "In game: {0}", "Oyunda: {0}", "Im Spiel: {0}", "En juego: {0}", "En jeu : {0}", "In gioco: {0}",
            "Em jogo: {0}", "В игре: {0}", "游戏中：{0}", "ゲーム中: {0}"],
        ["Status_Hidden"] = [
            "Overlay hidden. Press Ctrl+Shift+O to show it again.",
            "Overlay gizlendi. Ctrl+Shift+O ile geri açabilirsin.",
            "Overlay ausgeblendet. Mit Ctrl+Shift+O wieder einblenden.",
            "Overlay oculto. Pulsa Ctrl+Shift+O para mostrarlo de nuevo.",
            "Overlay masqué. Appuyez sur Ctrl+Shift+O pour le réafficher.",
            "Overlay nascosto. Premi Ctrl+Shift+O per mostrarlo di nuovo.",
            "Overlay oculto. Pressione Ctrl+Shift+O para mostrá-lo novamente.",
            "Оверлей скрыт. Нажмите Ctrl+Shift+O, чтобы показать снова.",
            "叠加层已隐藏。按 Ctrl+Shift+O 重新显示。",
            "オーバーレイを非表示にしました。Ctrl+Shift+O で再表示します。"],
        ["Status_Shown"] = [
            "Overlay is on screen.", "Overlay ekranda.", "Overlay wird angezeigt.", "El overlay está en pantalla.",
            "L'overlay est affiché.", "L'overlay è sullo schermo.", "O overlay está na tela.", "Оверлей на экране.",
            "叠加层正在显示。", "オーバーレイを表示中です。"],
        ["Status_Off"] = [
            "Overlay is turned off.", "Overlay kapalı.", "Overlay ist ausgeschaltet.", "El overlay está desactivado.",
            "L'overlay est désactivé.", "L'overlay è disattivato.", "O overlay está desativado.", "Оверлей отключён.",
            "叠加层已关闭。", "オーバーレイはオフです。"],
        ["Warn_PawnIo"] = [
            "CPU temperature can't be read: the PawnIO driver is needed.",
            "CPU sıcaklığı okunamıyor: bunun için PawnIO sürücüsü gerekli.",
            "CPU-Temperatur nicht lesbar: Der PawnIO-Treiber wird benötigt.",
            "No se puede leer la temperatura de la CPU: se necesita el controlador PawnIO.",
            "Impossible de lire la température du CPU : le pilote PawnIO est requis.",
            "Impossibile leggere la temperatura della CPU: serve il driver PawnIO.",
            "Não foi possível ler a temperatura da CPU: o driver PawnIO é necessário.",
            "Не удаётся прочитать температуру CPU: нужен драйвер PawnIO.",
            "无法读取 CPU 温度：需要 PawnIO 驱动。",
            "CPU 温度を読み取れません: PawnIO ドライバーが必要です。"],
        ["Warn_FpsFailed"] = [
            "FPS measurement could not start: {0}", "FPS ölçümü başlatılamadı: {0}",
            "FPS-Messung konnte nicht starten: {0}", "No se pudo iniciar la medición de FPS: {0}",
            "Impossible de démarrer la mesure des FPS : {0}", "Impossibile avviare la misurazione degli FPS: {0}",
            "Não foi possível iniciar a medição de FPS: {0}", "Не удалось запустить измерение FPS: {0}",
            "无法启动 FPS 测量：{0}", "FPS の計測を開始できません: {0}"],
        ["Warn_Hotkey"] = [
            "Ctrl+Shift+O is used by another app; use Show / hide in the tray menu.",
            "Ctrl+Shift+O başka bir uygulama tarafından kullanılıyor; tepsi menüsündeki göster / gizle'yi kullan.",
            "Ctrl+Shift+O wird von einer anderen App verwendet; nutze Ein-/Ausblenden im Tray-Menü.",
            "Otra aplicación usa Ctrl+Shift+O; usa Mostrar / ocultar en el menú de la bandeja.",
            "Ctrl+Shift+O est utilisé par une autre application ; utilisez Afficher / masquer dans le menu de la zone de notification.",
            "Ctrl+Shift+O è usato da un'altra app; usa Mostra / nascondi nel menu dell'area di notifica.",
            "Ctrl+Shift+O está sendo usado por outro app; use Mostrar / ocultar no menu da bandeja.",
            "Ctrl+Shift+O занят другим приложением; используйте «Показать / скрыть» в меню трея.",
            "Ctrl+Shift+O 已被其他应用占用；请使用托盘菜单中的“显示 / 隐藏”。",
            "Ctrl+Shift+O は別のアプリが使用中です。トレイメニューの「表示 / 非表示」を使ってください。"],
        ["Btn_InstallPawnIo"] = [
            "Install PawnIO", "PawnIO'yu kur", "PawnIO installieren", "Instalar PawnIO", "Installer PawnIO",
            "Installa PawnIO", "Instalar PawnIO", "Установить PawnIO", "安装 PawnIO", "PawnIO をインストール"],
        ["Btn_Installing"] = [
            "Installing…", "Kuruluyor…", "Wird installiert…", "Instalando…", "Installation…", "Installazione…",
            "Instalando…", "Установка…", "正在安装…", "インストール中…"],
        ["Msg_PawnIoFailed"] = [
            "PawnIO could not be installed. Its download page is opening in your browser.",
            "PawnIO kurulamadı. Kurulum sayfası tarayıcıda açılıyor.",
            "PawnIO konnte nicht installiert werden. Die Download-Seite wird im Browser geöffnet.",
            "No se pudo instalar PawnIO. Se abrirá su página de descarga en el navegador.",
            "PawnIO n'a pas pu être installé. Sa page de téléchargement s'ouvre dans le navigateur.",
            "Impossibile installare PawnIO. La pagina di download si apre nel browser.",
            "Não foi possível instalar o PawnIO. A página de download será aberta no navegador.",
            "Не удалось установить PawnIO. Страница загрузки откроется в браузере.",
            "无法安装 PawnIO。将在浏览器中打开下载页面。",
            "PawnIO をインストールできませんでした。ダウンロードページをブラウザーで開きます。"],
        ["Btn_OpenLog"] = [
            "Open error log", "Hata kaydını aç", "Fehlerprotokoll öffnen", "Abrir registro de errores",
            "Ouvrir le journal d'erreurs", "Apri registro errori", "Abrir registro de erros", "Открыть журнал ошибок",
            "打开错误日志", "エラーログを開く"],
        ["Tip_OpenLog"] = [
            "If something goes wrong, send this file to the developer",
            "Bir sorun olursa bu dosyayı geliştiriciye gönder",
            "Wenn etwas schiefgeht, sende diese Datei an den Entwickler",
            "Si algo falla, envía este archivo al desarrollador",
            "En cas de problème, envoyez ce fichier au développeur",
            "Se qualcosa non va, invia questo file allo sviluppatore",
            "Se algo der errado, envie este arquivo ao desenvolvedor",
            "Если что-то пойдёт не так, отправьте этот файл разработчику",
            "如果出现问题，请将此文件发送给开发者",
            "問題が起きたら、このファイルを開発者に送ってください"],
        ["Msg_NoLog"] = [
            "No errors have been logged yet.", "Henüz hiç hata kaydedilmedi.", "Bisher wurden keine Fehler protokolliert.",
            "Todavía no se ha registrado ningún error.", "Aucune erreur n'a encore été enregistrée.",
            "Non è ancora stato registrato alcun errore.", "Nenhum erro foi registrado ainda.",
            "Ошибок пока не зафиксировано.", "尚未记录任何错误。", "まだエラーは記録されていません。"],
        ["Footer"] = [
            "Version {0}. Closing this window keeps FPSMonitor running in the tray. To quit, right-click the icon next to the clock and choose Exit.",
            "Sürüm {0}. Pencereyi kapatınca FPSMonitor tepside çalışmaya devam eder. Tamamen kapatmak için saatin yanındaki simgeye sağ tıkla ve Çıkış'ı seç.",
            "Version {0}. Beim Schließen läuft FPSMonitor im Infobereich weiter. Zum Beenden das Symbol neben der Uhr rechtsklicken und Beenden wählen.",
            "Versión {0}. Al cerrar esta ventana, FPSMonitor sigue en la bandeja. Para salir, haz clic derecho en el icono junto al reloj y elige Salir.",
            "Version {0}. Fermer cette fenêtre laisse FPSMonitor actif dans la zone de notification. Pour quitter, faites un clic droit sur l'icône près de l'horloge et choisissez Quitter.",
            "Versione {0}. Chiudendo la finestra FPSMonitor resta attivo nell'area di notifica. Per uscire, fai clic destro sull'icona vicino all'orologio e scegli Esci.",
            "Versão {0}. Ao fechar esta janela, o FPSMonitor continua na bandeja. Para sair, clique com o botão direito no ícone ao lado do relógio e escolha Sair.",
            "Версия {0}. После закрытия окна FPSMonitor продолжает работать в трее. Чтобы выйти, щёлкните правой кнопкой по значку у часов и выберите «Выход».",
            "版本 {0}。关闭此窗口后 FPSMonitor 会继续在托盘中运行。要退出，请右键单击时钟旁的图标并选择“退出”。",
            "バージョン {0}。このウィンドウを閉じても FPSMonitor はトレイで動作し続けます。終了するには時計の横のアイコンを右クリックし「終了」を選びます。"],
        ["Tray_Open"] = [
            "Open FPSMonitor", "FPSMonitor'ü aç", "FPSMonitor öffnen", "Abrir FPSMonitor", "Ouvrir FPSMonitor",
            "Apri FPSMonitor", "Abrir FPSMonitor", "Открыть FPSMonitor", "打开 FPSMonitor", "FPSMonitor を開く"],
        ["Tray_Toggle"] = [
            "Show / hide overlay   (Ctrl+Shift+O)", "Overlay'i göster / gizle   (Ctrl+Shift+O)",
            "Overlay ein-/ausblenden   (Ctrl+Shift+O)", "Mostrar / ocultar overlay   (Ctrl+Shift+O)",
            "Afficher / masquer l'overlay   (Ctrl+Shift+O)", "Mostra / nascondi overlay   (Ctrl+Shift+O)",
            "Mostrar / ocultar overlay   (Ctrl+Shift+O)", "Показать / скрыть оверлей   (Ctrl+Shift+O)",
            "显示 / 隐藏叠加层   (Ctrl+Shift+O)", "オーバーレイの表示 / 非表示   (Ctrl+Shift+O)"],
        ["Tray_Exit"] = ["Exit", "Çıkış", "Beenden", "Salir", "Quitter", "Esci", "Sair", "Выход", "退出", "終了"],
        ["Pos_Title"] = [
            "Where on screen?", "Ekranda nerede dursun?", "Wo auf dem Bildschirm?", "¿En qué parte de la pantalla?",
            "Où à l'écran ?", "Dove sullo schermo?", "Onde na tela?", "Где на экране?", "显示在屏幕哪里？", "画面のどこに表示？"],
        ["Pos_Hint"] = [
            "Pick a corner, or press Drag to move and move the preview on the small screen.",
            "Hazır bir köşe seç ya da Sürükleyerek taşı'ya basıp küçük ekrandaki göstergeyi taşı.",
            "Wähle eine Ecke oder klicke auf Ziehen und verschiebe die Vorschau auf dem kleinen Bildschirm.",
            "Elige una esquina, o pulsa Arrastrar y mueve la vista previa en la pantalla pequeña.",
            "Choisissez un coin, ou cliquez sur Glisser et déplacez l'aperçu sur le petit écran.",
            "Scegli un angolo, oppure premi Trascina e sposta l'anteprima sul piccolo schermo.",
            "Escolha um canto, ou clique em Arrastar e mova a prévia na tela pequena.",
            "Выберите угол или нажмите «Перетащить» и двигайте превью на маленьком экране.",
            "选择一个角落，或点击“拖动”后在小屏幕上移动预览。",
            "角を選ぶか、「ドラッグで移動」を押して小さな画面のプレビューを動かします。"],
        ["Btn_Drag"] = [
            "Drag to move", "Sürükleyerek taşı", "Ziehen", "Arrastrar", "Glisser", "Trascina", "Arrastrar",
            "Перетащить", "拖动", "ドラッグで移動"],
        ["Tip_Drag"] = [
            "While on, drag the preview with the mouse; the overlay follows if it is showing.",
            "Açıkken küçük ekrandaki göstergeyi fareyle sürükleyebilirsin; overlay ekrandaysa o da birlikte kayar.",
            "Wenn aktiv, die Vorschau mit der Maus ziehen; das Overlay folgt, wenn es angezeigt wird.",
            "Mientras está activo, arrastra la vista previa con el ratón; el overlay la sigue si está visible.",
            "Activé, faites glisser l'aperçu à la souris ; l'overlay suit s'il est affiché.",
            "Quando è attivo, trascina l'anteprima con il mouse; l'overlay la segue se è visibile.",
            "Ativado, arraste a prévia com o mouse; o overlay acompanha se estiver visível.",
            "Когда включено, перетаскивайте превью мышью; оверлей следует за ним, если он показан.",
            "开启后可用鼠标拖动预览；叠加层显示时会同步移动。",
            "オンの間はマウスでプレビューをドラッグできます。オーバーレイ表示中は一緒に動きます。"],
        ["Pos_TL"] = ["Top left", "Sol üst", "Oben links", "Arriba izquierda", "En haut à gauche", "In alto a sinistra", "Superior esquerdo", "Слева сверху", "左上", "左上"],
        ["Pos_TC"] = ["Top center", "Üst orta", "Oben Mitte", "Arriba centro", "En haut au centre", "In alto al centro", "Superior central", "Сверху по центру", "顶部居中", "上中央"],
        ["Pos_TR"] = ["Top right", "Sağ üst", "Oben rechts", "Arriba derecha", "En haut à droite", "In alto a destra", "Superior direito", "Справа сверху", "右上", "右上"],
        ["Pos_BL"] = ["Bottom left", "Sol alt", "Unten links", "Abajo izquierda", "En bas à gauche", "In basso a sinistra", "Inferior esquerdo", "Слева снизу", "左下", "左下"],
        ["Pos_BR"] = ["Bottom right", "Sağ alt", "Unten rechts", "Abajo derecha", "En bas à droite", "In basso a destra", "Inferior direito", "Справа снизу", "右下", "右下"],
        ["Opt_EdgeGap"] = [
            "Leave a small gap at the edge", "Kenarda küçük boşluk bırak", "Kleinen Abstand zum Rand lassen",
            "Dejar un pequeño margen en el borde", "Laisser un petit espace au bord", "Lascia un piccolo margine dal bordo",
            "Deixar um pequeno espaço na borda", "Небольшой отступ от края", "与边缘保留小间距", "端に少し余白を空ける"],
        ["Show_Title"] = [
            "When to show it?", "Ne zaman görünsün?", "Wann anzeigen?", "¿Cuándo mostrarlo?", "Quand l'afficher ?",
            "Quando mostrarlo?", "Quando mostrar?", "Когда показывать?", "何时显示？", "いつ表示する？"],
        ["Show_Game"] = ["While gaming", "Oyun açıkken", "Beim Spielen", "Al jugar", "En jeu", "Durante il gioco", "Ao jogar", "Во время игры", "游戏时", "ゲーム中"],
        ["Show_Always"] = ["Always", "Hep göster", "Immer", "Siempre", "Toujours", "Sempre", "Sempre", "Всегда", "始终", "常に"],
        ["Show_Never"] = ["Never", "Gösterme", "Nie", "Nunca", "Jamais", "Mai", "Nunca", "Никогда", "从不", "表示しない"],
        ["Opt_Autostart"] = [
            "Start in the background with Windows", "Windows açılınca arka planda başlat",
            "Mit Windows im Hintergrund starten", "Iniciar en segundo plano con Windows",
            "Démarrer en arrière-plan avec Windows", "Avvia in background con Windows",
            "Iniciar em segundo plano com o Windows", "Запускать в фоне вместе с Windows",
            "随 Windows 在后台启动", "Windows 起動時にバックグラウンドで開始"],
        ["FontSize"] = [
            "Text size", "Yazı boyutu", "Textgröße", "Tamaño del texto", "Taille du texte", "Dimensione del testo",
            "Tamanho do texto", "Размер текста", "文字大小", "文字サイズ"],
        ["Metrics_Title"] = [
            "What to show?", "Neler görünsün?", "Was anzeigen?", "¿Qué mostrar?", "Qu'afficher ?", "Cosa mostrare?",
            "O que mostrar?", "Что показывать?", "显示哪些内容？", "何を表示する？"],
        ["M_FrameTime"] = [
            "Frame time (ms)", "Kare süresi (ms)", "Frametime (ms)", "Tiempo de fotograma (ms)", "Temps d'image (ms)",
            "Tempo per frame (ms)", "Tempo de quadro (ms)", "Время кадра (мс)", "帧时间 (ms)", "フレームタイム (ms)"],
        ["M_CpuLoad"] = ["CPU usage", "CPU kullanımı", "CPU-Auslastung", "Uso de CPU", "Utilisation CPU", "Utilizzo CPU", "Uso da CPU", "Загрузка CPU", "CPU 占用", "CPU 使用率"],
        ["M_CpuTemp"] = ["CPU temperature", "CPU sıcaklığı", "CPU-Temperatur", "Temperatura de CPU", "Température CPU", "Temperatura CPU", "Temperatura da CPU", "Температура CPU", "CPU 温度", "CPU 温度"],
        ["M_GpuLoad"] = ["GPU usage", "GPU kullanımı", "GPU-Auslastung", "Uso de GPU", "Utilisation GPU", "Utilizzo GPU", "Uso da GPU", "Загрузка GPU", "GPU 占用", "GPU 使用率"],
        ["M_GpuTemp"] = ["GPU temperature", "GPU sıcaklığı", "GPU-Temperatur", "Temperatura de GPU", "Température GPU", "Temperatura GPU", "Temperatura da GPU", "Температура GPU", "GPU 温度", "GPU 温度"],
        ["M_Vram"] = [
            "Video memory (VRAM)", "Ekran kartı belleği (VRAM)", "Grafikspeicher (VRAM)", "Memoria de vídeo (VRAM)",
            "Mémoire vidéo (VRAM)", "Memoria video (VRAM)", "Memória de vídeo (VRAM)", "Видеопамять (VRAM)",
            "显存 (VRAM)", "ビデオメモリ (VRAM)"],
        ["Mode_Title"] = ["Mode", "Mod", "Modus", "Modo", "Mode", "Modalità", "Modo", "Режим", "模式", "モード"],
        ["Mode_Standard"] = ["Standard", "Standart", "Standard", "Estándar", "Standard", "Standard", "Padrão", "Обычный", "标准", "標準"],
        ["Mode_Advanced"] = ["Advanced", "Gelişmiş", "Erweitert", "Avanzado", "Avancé", "Avanzata", "Avançado", "Расширенный", "高级", "詳細"],
        ["Mode_AdvHint"] = [
            "Add any sensor: per-core temperature, MHz, watts, fans and more.",
            "Çekirdek başına sıcaklık, MHz, Watt, fan gibi her sensörü ekleyebilirsin.",
            "Beliebige Sensoren hinzufügen: Temperatur pro Kern, MHz, Watt, Lüfter und mehr.",
            "Añade cualquier sensor: temperatura por núcleo, MHz, vatios, ventiladores y más.",
            "Ajoutez n'importe quel capteur : température par cœur, MHz, watts, ventilateurs, etc.",
            "Aggiungi qualsiasi sensore: temperatura per core, MHz, watt, ventole e altro.",
            "Adicione qualquer sensor: temperatura por núcleo, MHz, watts, ventoinhas e mais.",
            "Добавьте любой датчик: температура по ядрам, МГц, ватты, вентиляторы и другое.",
            "可添加任意传感器：每核温度、MHz、功耗、风扇等。",
            "任意のセンサーを追加できます: コアごとの温度、MHz、ワット、ファンなど。"],
        ["Btn_Sensors"] = [
            "Choose sensors…", "Sensörleri seç…", "Sensoren wählen…", "Elegir sensores…", "Choisir les capteurs…",
            "Scegli sensori…", "Escolher sensores…", "Выбрать датчики…", "选择传感器…", "センサーを選択…"],
        ["Sensors_None"] = [
            "No sensors selected yet", "Henüz sensör seçilmedi", "Noch keine Sensoren gewählt", "Aún no hay sensores elegidos",
            "Aucun capteur choisi", "Nessun sensore scelto", "Nenhum sensor escolhido", "Датчики не выбраны",
            "尚未选择传感器", "センサーは未選択です"],
        ["Sensors_Count"] = [
            "{0} sensors selected", "{0} sensör seçili", "{0} Sensoren gewählt", "{0} sensores elegidos",
            "{0} capteurs choisis", "{0} sensori scelti", "{0} sensores escolhidos", "Выбрано датчиков: {0}",
            "已选择 {0} 个传感器", "{0} 個のセンサーを選択中"],
        ["Language"] = ["Language", "Dil", "Sprache", "Idioma", "Langue", "Lingua", "Idioma", "Язык", "语言", "言語"],
        ["Err_Title"] = [
            "FPSMonitor error", "FPSMonitor hatası", "FPSMonitor-Fehler", "Error de FPSMonitor", "Erreur FPSMonitor",
            "Errore di FPSMonitor", "Erro do FPSMonitor", "Ошибка FPSMonitor", "FPSMonitor 错误", "FPSMonitor エラー"],
        ["Err_Saved"] = [
            "Details were saved to:", "Ayrıntılar kaydedildi:", "Details gespeichert in:", "Detalles guardados en:",
            "Détails enregistrés dans :", "Dettagli salvati in:", "Detalhes salvos em:", "Подробности сохранены в:",
            "详细信息已保存到：", "詳細の保存先:"],
        ["Err_Autostart"] = [
            "The startup task could not be created.", "Zamanlanmış görev oluşturulamadı.",
            "Die Autostart-Aufgabe konnte nicht erstellt werden.", "No se pudo crear la tarea de inicio.",
            "Impossible de créer la tâche de démarrage.", "Impossibile creare l'attività di avvio.",
            "Não foi possível criar a tarefa de inicialização.", "Не удалось создать задачу автозапуска.",
            "无法创建开机启动任务。", "スタートアップタスクを作成できませんでした。"],
        ["Sens_Title"] = [
            "FPSMonitor — Sensors (Advanced)", "FPSMonitor — Sensörler (Gelişmiş)", "FPSMonitor — Sensoren (Erweitert)",
            "FPSMonitor — Sensores (Avanzado)", "FPSMonitor — Capteurs (Avancé)", "FPSMonitor — Sensori (Avanzata)",
            "FPSMonitor — Sensores (Avançado)", "FPSMonitor — Датчики (Расширенный)", "FPSMonitor — 传感器（高级）",
            "FPSMonitor — センサー（詳細）"],
        ["Sens_Search"] = ["_Search:", "_Ara:", "_Suchen:", "_Buscar:", "_Rechercher :", "_Cerca:", "_Pesquisar:", "_Поиск:", "搜索(_S)：", "検索(_S):"],
        ["Sens_Help"] = [
            "Ticked sensors appear on the overlay below the standard lines. Saved when you close this window.",
            "İşaretlediğin sensörler overlay'de standart satırların altında görünür. Pencereyi kapatınca kaydedilir.",
            "Markierte Sensoren erscheinen im Overlay unter den Standardzeilen. Wird beim Schließen gespeichert.",
            "Los sensores marcados aparecen en el overlay debajo de las líneas estándar. Se guarda al cerrar esta ventana.",
            "Les capteurs cochés s'affichent dans l'overlay sous les lignes standard. Enregistré à la fermeture.",
            "I sensori selezionati compaiono nell'overlay sotto le righe standard. Salvato alla chiusura.",
            "Os sensores marcados aparecem no overlay abaixo das linhas padrão. Salvo ao fechar esta janela.",
            "Отмеченные датчики появятся в оверлее под стандартными строками. Сохраняется при закрытии окна.",
            "勾选的传感器会显示在叠加层标准行下方。关闭窗口时保存。",
            "チェックしたセンサーは標準の行の下に表示されます。ウィンドウを閉じると保存されます。"],
        ["Sens_Show"] = ["Show", "Göster", "Anzeigen", "Mostrar", "Afficher", "Mostra", "Mostrar", "Показ", "显示", "表示"],
        ["Sens_Hw"] = ["Hardware", "Donanım", "Hardware", "Hardware", "Matériel", "Hardware", "Hardware", "Устройство", "硬件", "ハードウェア"],
        ["Sens_Name"] = ["Sensor", "Sensör", "Sensor", "Sensor", "Capteur", "Sensore", "Sensor", "Датчик", "传感器", "センサー"],
        ["Sens_Value"] = ["Value", "Değer", "Wert", "Valor", "Valeur", "Valore", "Valor", "Значение", "数值", "値"],
    };
}
