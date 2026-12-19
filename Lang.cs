// Textos da interface. A chave é o texto em português; as colunas seguem a ordem de All.
using System;
using System.Collections.Generic;
using System.Globalization;

static class Lang
{
    public static readonly string[][] All =
    {
        new[] { "pt", "Português" }, new[] { "en", "English" }, new[] { "es", "Español" }, new[] { "fr", "Français" },
        new[] { "de", "Deutsch" }, new[] { "it", "Italiano" }, new[] { "ru", "Русский" }, new[] { "ja", "日本語" },
        new[] { "ko", "한국어" }, new[] { "zh", "简体中文" }
    };

    static int current;
    public static bool English { get { return current == 1; } }

    // Nulo: segue o idioma do Windows; se não houver tradução, inglês.
    public static void Set(string code)
    {
        if (code == null) code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        int i = Array.FindIndex(All, x => x[0] == code);
        current = i < 0 ? 1 : i;
    }

    public static string T(string pt)
    {
        string[] row;
        return current == 0 || !Table.TryGetValue(pt, out row) ? pt : row[current - 1];
    }

    // en, es, fr, de, it, ru, ja, ko, zh
    static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
    {
        // Player
        { "Anterior", new[] { "Previous", "Anterior", "Précédent", "Zurück", "Precedente", "Назад", "前へ", "이전", "上一首" } },
        { "Próxima", new[] { "Next", "Siguiente", "Suivant", "Weiter", "Successivo", "Далее", "次へ", "다음", "下一首" } },
        { "Tocar", new[] { "Play", "Reproducir", "Lecture", "Wiedergeben", "Riproduci", "Воспроизвести", "再生", "재생", "播放" } },
        { "Pausar", new[] { "Pause", "Pausar", "Pause", "Pausieren", "Pausa", "Пауза", "一時停止", "일시정지", "暂停" } },
        { "Tocar ou pausar", new[] { "Play or pause", "Reproducir o pausar", "Lecture ou pause", "Wiedergeben oder pausieren", "Riproduci o metti in pausa", "Воспроизведение или пауза", "再生または一時停止", "재생 또는 일시정지", "播放或暂停" } },
        { "Abrindo o Spotify...", new[] { "Opening Spotify...", "Abriendo Spotify...", "Ouverture de Spotify...", "Spotify wird geöffnet...", "Apertura di Spotify...", "Открываю Spotify...", "Spotify を開いています...", "Spotify 여는 중...", "正在打开 Spotify..." } },
        { "Abrir o Spotify e tocar", new[] { "Open Spotify and play", "Abrir Spotify y reproducir", "Ouvrir Spotify et lancer la lecture", "Spotify öffnen und wiedergeben", "Apri Spotify e riproduci", "Открыть Spotify и включить", "Spotify を開いて再生", "Spotify를 열고 재생", "打开 Spotify 并播放" } },

        // Menu do player
        { "Abrir Spotify", new[] { "Open Spotify", "Abrir Spotify", "Ouvrir Spotify", "Spotify öffnen", "Apri Spotify", "Открыть Spotify", "Spotify を開く", "Spotify 열기", "打开 Spotify" } },
        { "Abrir a fila ao clicar na música", new[] { "Open the queue when clicking the song", "Abrir la cola al hacer clic en la canción", "Ouvrir la file d'attente en cliquant sur le titre", "Warteschlange beim Klick auf den Song öffnen", "Apri la coda facendo clic sul brano", "Открывать очередь по щелчку на песне", "曲をクリックしたらキューを開く", "노래를 클릭하면 재생목록 열기", "点击歌曲时打开播放队列" } },
        { "Mostrar a próxima música", new[] { "Show the next song", "Mostrar la siguiente canción", "Afficher le titre suivant", "Nächsten Song anzeigen", "Mostra il brano successivo", "Показывать следующую песню", "次の曲を表示", "다음 노래 표시", "显示下一首歌曲" } },
        { "Avisar Caps, Num e Scroll Lock", new[] { "Show Caps, Num and Scroll Lock changes", "Avisar de Caps, Num y Scroll Lock", "Signaler Caps, Num et Scroll Lock", "Caps, Num und Scroll Lock anzeigen", "Avvisa per Caps, Num e Scroll Lock", "Сообщать о Caps, Num и Scroll Lock", "Caps、Num、Scroll Lock を通知", "Caps, Num, Scroll Lock 알림", "提示 Caps、Num 和 Scroll Lock" } },
        { "Abrir o mixer no botão de som", new[] { "Open the mixer from the sound button", "Abrir el mezclador con el botón de sonido", "Ouvrir le mélangeur avec le bouton du son", "Mixer über das Lautstärkesymbol öffnen", "Apri il mixer dal pulsante audio", "Открывать микшер кнопкой звука", "音量ボタンでミキサーを開く", "소리 버튼으로 믹서 열기", "点击声音按钮打开合成器" } },
        { "Idioma", new[] { "Language", "Idioma", "Langue", "Sprache", "Lingua", "Язык", "言語", "언어", "语言" } },
        { "Automático (Windows)", new[] { "Automatic (Windows)", "Automático (Windows)", "Automatique (Windows)", "Automatisch (Windows)", "Automatico (Windows)", "Автоматически (Windows)", "自動 (Windows)", "자동 (Windows)", "自动 (Windows)" } },
        { "Iniciar com o Windows", new[] { "Start with Windows", "Iniciar con Windows", "Démarrer avec Windows", "Mit Windows starten", "Avvia con Windows", "Запускать вместе с Windows", "Windows の起動時に開始", "Windows 시작 시 실행", "随 Windows 启动" } },
        { "Fechar mini player", new[] { "Close mini player", "Cerrar mini reproductor", "Fermer le mini-lecteur", "Mini-Player schließen", "Chiudi mini player", "Закрыть мини-плеер", "ミニプレーヤーを閉じる", "미니 플레이어 닫기", "关闭迷你播放器" } },

        // Fila e próxima música
        { "A seguir", new[] { "Up next", "A continuación", "À suivre", "Als Nächstes", "Prossimo", "Далее", "次に再生", "다음 곡", "接下来播放" } },
        { "Tocando agora", new[] { "Now playing", "Reproduciendo", "En cours de lecture", "Läuft gerade", "In riproduzione", "Сейчас играет", "再生中", "재생 중", "正在播放" } },
        { "A fila está vazia", new[] { "The queue is empty", "La cola está vacía", "La file d'attente est vide", "Die Warteschlange ist leer", "La coda è vuota", "Очередь пуста", "キューは空です", "재생목록이 비어 있습니다", "播放队列为空" } },

        // Teclas
        { "{0} ativado", new[] { "{0} on", "{0} activado", "{0} activé", "{0} ein", "{0} attivato", "{0} включён", "{0} オン", "{0} 켜짐", "{0} 已开启" } },
        { "{0} desativado", new[] { "{0} off", "{0} desactivado", "{0} désactivé", "{0} aus", "{0} disattivato", "{0} выключен", "{0} オフ", "{0} 꺼짐", "{0} 已关闭" } },

        // Mixer
        { "Mixer de volume", new[] { "Volume mixer", "Mezclador de volumen", "Mélangeur de volume", "Lautstärkemixer", "Mixer volume", "Микшер громкости", "音量ミキサー", "볼륨 믹서", "音量合成器" } },
        { "Volume de {0}", new[] { "{0} volume", "Volumen de {0}", "Volume de {0}", "Lautstärke von {0}", "Volume di {0}", "Громкость: {0}", "{0} の音量", "{0} 볼륨", "{0} 的音量" } },
        { "mudo", new[] { "muted", "silencio", "muet", "stumm", "muto", "без звука", "ミュート", "음소거", "静音" } },
        { "Silenciar", new[] { "Mute", "Silenciar", "Couper le son", "Stummschalten", "Disattiva audio", "Отключить звук", "ミュート", "음소거", "静音" } },
        { "Ativar som", new[] { "Unmute", "Activar sonido", "Rétablir le son", "Stummschaltung aufheben", "Riattiva audio", "Включить звук", "ミュート解除", "음소거 해제", "取消静音" } },
        { "Sons do sistema", new[] { "System sounds", "Sonidos del sistema", "Sons système", "Systemsounds", "Suoni di sistema", "Системные звуки", "システム音", "시스템 소리", "系统声音" } },
        { "Mais configurações de som", new[] { "More sound settings", "Más opciones de sonido", "Plus de paramètres de son", "Weitere Soundeinstellungen", "Altre impostazioni audio", "Другие параметры звука", "その他のサウンド設定", "추가 소리 설정", "更多声音设置" } },
        { "Nenhuma saída de som encontrada", new[] { "No sound output found", "No se encontró ninguna salida de sonido", "Aucune sortie audio trouvée", "Keine Audioausgabe gefunden", "Nessuna uscita audio trovata", "Устройство вывода звука не найдено", "サウンド出力が見つかりません", "소리 출력 장치 없음", "未找到声音输出设备" } },
        { "Sem saída de som", new[] { "No sound output", "Sin salida de sonido", "Aucune sortie audio", "Keine Audioausgabe", "Nessuna uscita audio", "Нет вывода звука", "サウンド出力なし", "소리 출력 없음", "无声音输出" } },
        { "Nenhum app usando o som", new[] { "No apps are using sound", "Ninguna app está usando el sonido", "Aucune application n'utilise le son", "Keine App verwendet Audio", "Nessuna app sta usando l'audio", "Ни одно приложение не использует звук", "サウンドを使用中のアプリはありません", "소리를 사용하는 앱 없음", "没有应用正在使用声音" } },

        // Menu do botão de som
        { "Configurações rápidas", new[] { "Quick settings", "Configuración rápida", "Paramètres rapides", "Schnelleinstellungen", "Impostazioni rapide", "Быстрые параметры", "クイック設定", "빠른 설정", "快速设置" } },
        { "Mixer do Windows", new[] { "Windows mixer", "Mezclador de Windows", "Mélangeur Windows", "Windows-Mixer", "Mixer di Windows", "Микшер Windows", "Windows のミキサー", "Windows 믹서", "Windows 合成器" } },
        { "Configurações de som", new[] { "Sound settings", "Configuración de sonido", "Paramètres de son", "Soundeinstellungen", "Impostazioni audio", "Параметры звука", "サウンドの設定", "소리 설정", "声音设置" } },
    };
}
