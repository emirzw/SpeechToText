using System;
using System.IO;
using NAudio.Wave;
using Vosk;

class Program
{
    static Model? model;
    static VoskRecognizer? recognizer;
    static WaveInEvent? waveIn;

    static void Main()
    {
        // Konsol Türkçe karakterler için
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        // Vosk loglarını sessize al
        Vosk.Vosk.SetLogLevel(0);

        // Model klasörü: bin\...\models\tr
        var modelPath = Path.Combine(AppContext.BaseDirectory, "models", "tr");
        if (!Directory.Exists(modelPath))
        {
            Console.WriteLine($"Model klasörü bulunamadı: {modelPath}");
            Console.WriteLine("Lütfen Türkçe Vosk modelini indirip models\\tr içine çıkarın.");
            return;
        }

        // Model ve tanıyıcı
        model = new Model(modelPath);
        recognizer = new VoskRecognizer(model, 16000.0f);
        recognizer.SetMaxAlternatives(0);
        recognizer.SetWords(true);

        // Mikrofonu 16kHz / 16bit / Mono aç
        waveIn = new WaveInEvent
        {
            WaveFormat = new WaveFormat(16000, 16, 1)
        };
        waveIn.DataAvailable += WaveIn_DataAvailable;
        waveIn.RecordingStopped += (s, e) =>
        {
            waveIn?.Dispose();
            recognizer?.Dispose();
            model?.Dispose();
        };

        waveIn.StartRecording();
        Console.WriteLine("Konuşmaya başlayabilirsiniz. Çıkmak için ENTER'a basın.\n");

        Console.ReadLine();
        waveIn.StopRecording();
    }

    static void WaveIn_DataAvailable(object? sender, WaveInEventArgs e)
    {
        if (recognizer == null) return;

        // Tam cümle olduysa true döner; değilse partial (ara) sonuç verir
        if (recognizer.AcceptWaveform(e.Buffer, e.BytesRecorded))
        {
            var json = recognizer.Result();
            var text = ExtractField(json, "text");
            if (!string.IsNullOrWhiteSpace(text))
            {
                Console.WriteLine($"[Tamamlandı] {text}");
            }
        }
        else
        {
            var json = recognizer.PartialResult();
            var text = ExtractField(json, "partial");
            if (!string.IsNullOrWhiteSpace(text))
            {
                Console.WriteLine($"[Ara] {text}");
            }
        }
    }

    // Küçük yardımcı: JSON içinden "text" / "partial" alanını hızlıca çek
    static string ExtractField(string json, string fieldName)
    {
        var key = $"\"{fieldName}\" : \"";
        var i = json.IndexOf(key, StringComparison.Ordinal);
        if (i >= 0)
        {
            i += key.Length;
            var j = json.IndexOf('"', i);
            if (j > i) return json.Substring(i, j - i);
        }
        return string.Empty;
    }
}
