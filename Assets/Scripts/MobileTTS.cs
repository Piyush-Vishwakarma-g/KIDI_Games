using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

public class MobileTTS : MonoBehaviour
{
    [Header("Playful Childlike Voice Settings")]
    [Tooltip("Speech speed for mobile TTS (1.0 = normal, 0.98 = warm/clear).")]
    [Range(0.5f, 1.5f)]
    [SerializeField] private float speechRate = 0.98f;

    [Tooltip("Voice pitch for mobile TTS (1.0 = normal, 1.30 = warm/childlike).")]
    [Range(0.5f, 2.0f)]
    [SerializeField] private float pitch = 1.30f;

    [Tooltip("Optional exact or partial voice name override (leave empty to auto-select a bright female/child voice).")]
    [SerializeField] private string preferredVoiceName = "";

    [Tooltip("Speech rate for Windows Editor preview (-10 to 10, 0 = natural).")]
    [Range(-5, 5)]
    [SerializeField] private int windowsEditorRate = 0;

    [Tooltip("Insert natural pauses after !, ?, and , so sentences sound warm and unhurried.")]
    [SerializeField] private bool addExpressivePauses = true;

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void _NativeTTS_Speak(string text);

    [DllImport("__Internal")]
    private static extern void _NativeTTS_Configure(float rate, float pitch, string preferredVoice);
#endif

    private AndroidJavaClass androidTTS;

    private void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        {
            AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            androidTTS = new AndroidJavaClass("com.yourcompany.nativeplugin.NativeTTS");
            androidTTS.CallStatic("setSpeechRate", speechRate);
            androidTTS.CallStatic("setPitch", pitch);
            if (!string.IsNullOrEmpty(preferredVoiceName))
            {
                androidTTS.CallStatic("setPreferredVoice", preferredVoiceName);
            }
            androidTTS.CallStatic("init", activity);
        }
#elif UNITY_IOS && !UNITY_EDITOR
        float iosRate = Mathf.Clamp(speechRate * 0.5f, 0.1f, 0.8f);
        _NativeTTS_Configure(iosRate, pitch, preferredVoiceName ?? string.Empty);
#endif
    }

    public void Speak()
    {
        if (GameManager.instance == null || GameManager.instance.title == null) return;

        SpeakTextInternal(GameManager.instance.title.text);
    }

    public void SpeakTxt(string _text)
    {
        SpeakTextInternal(_text);
    }
    public void ChangeSpeakTxt(TMP_Text _text)
    {
        string textToSpeak = _text != null ? _text.text : string.Empty;
        SpeakTextInternal(textToSpeak);
        //SpeakTextInternal(_text);
    }

    private void SpeakTextInternal(string text)
    {
        if (string.IsNullOrEmpty(text)) return;

#if UNITY_EDITOR_WIN
        SpeakInWindowsEditor(text);
        return;
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        if (androidTTS != null)
        {
            androidTTS.CallStatic("speak", FormatMobileExpressiveText(text));
        }
#elif UNITY_IOS && !UNITY_EDITOR
        _NativeTTS_Speak(FormatMobileExpressiveText(text));
#endif
    }

    private string FormatMobileExpressiveText(string text)
    {
        if (!addExpressivePauses || string.IsNullOrEmpty(text))
        {
            return text;
        }

        return text
            .Replace("! ", "! ... ")
            .Replace("? ", "? ... ")
            .Replace(", ", ", ... ");
    }

#if UNITY_EDITOR_WIN
    private void SpeakInWindowsEditor(string message)
    {
        string escapedMessage = message.Replace("'", "''");
        string escapedPreferred = (preferredVoiceName ?? string.Empty).Replace("'", "''");
        int clampedRate = Mathf.Clamp(windowsEditorRate, -10, 10);
        int pitchPercent = Mathf.Clamp(Mathf.RoundToInt((pitch - 1f) * 100f), -50, 100);
        string pitchAttr = pitchPercent >= 0 ? $"+{pitchPercent}%" : $"{pitchPercent}%";
        string command =
            "$ErrorActionPreference = 'Stop'; $syn = $null; $failed = $false; " +
            "try { " +
            "Add-Type -AssemblyName System.Speech; " +
            "$syn = New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
            $"$preferred = '{escapedPreferred}'; " +
            "$selected = $false; " +
            "if ($preferred -ne '') { " +
            "  $match = $syn.GetInstalledVoices() | Where-Object { $_.Enabled -and $_.VoiceInfo.Name -like \"*$preferred*\" } | Select-Object -First 1; " +
            "  if ($match -ne $null) { $syn.SelectVoice($match.VoiceInfo.Name); $selected = $true; } " +
            "} " +
            "if (-not $selected) { " +
            "  $childVoice = $syn.GetInstalledVoices() | Where-Object { $_.Enabled -and $_.VoiceInfo.Age -eq [System.Speech.Synthesis.VoiceAge]::Child -and $_.VoiceInfo.Culture.Name -like 'en-*' } | Select-Object -First 1; " +
            "  if ($childVoice -ne $null) { $syn.SelectVoice($childVoice.VoiceInfo.Name); $selected = $true; } " +
            "} " +
            "if (-not $selected) { " +
            "  $femaleUs = $syn.GetInstalledVoices() | Where-Object { $_.Enabled -and $_.VoiceInfo.Gender -eq [System.Speech.Synthesis.VoiceGender]::Female -and $_.VoiceInfo.Culture.Name -like 'en-*' } | Select-Object -First 1; " +
            "  if ($femaleUs -ne $null) { $syn.SelectVoice($femaleUs.VoiceInfo.Name); $selected = $true; } " +
            "} " +
            "if (-not $selected) { " +
            "  $syn.SelectVoiceByHints([System.Speech.Synthesis.VoiceGender]::Female, [System.Speech.Synthesis.VoiceAge]::Child, 0, [System.Globalization.CultureInfo]::GetCultureInfo('en-US')); " +
            "} " +
            $"$syn.Rate = {clampedRate}; " +
            "$syn.Volume = 100; " +
            "$syn.SetOutputToDefaultAudioDevice(); " +
            $"$safeText = [System.Security.SecurityElement]::Escape('{escapedMessage}'); " +
            (addExpressivePauses
                ? "$safeText = $safeText.Replace('!', \"!<break time='320ms'/>\").Replace('?', \"?<break time='350ms'/>\").Replace(',', \",<break time='160ms'/>\"); "
                : string.Empty) +
            $"$ssml = \"<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='en-US'><prosody pitch='{pitchAttr}'>$safeText</prosody></speak>\"; " +
            "$syn.SpeakSsml($ssml); " +
            "} catch { [Console]::Error.WriteLine($_.Exception.ToString()); $failed = $true; } " +
            "finally { if ($syn -ne $null) { $syn.Dispose(); } }; " +
            "if ($failed) { exit 1; }";
        string encodedCommand = Convert.ToBase64String(Encoding.Unicode.GetBytes(command));

        ProcessStartInfo psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -EncodedCommand {encodedCommand}",
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardError = true
        };

        Process process = new Process
        {
            StartInfo = psi
        };
        StringBuilder errorOutput = new StringBuilder();
        process.ErrorDataReceived += (sender, args) =>
        {
            if (!string.IsNullOrEmpty(args.Data))
            {
                lock (errorOutput)
                {
                    errorOutput.AppendLine(args.Data);
                }
            }
        };

        if (!process.Start())
        {
            process.Dispose();
            UnityEngine.Debug.LogError("Could not start PowerShell for Windows text-to-speech.");
            return;
        }

        process.BeginErrorReadLine();
        Task.Run(() =>
        {
            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                string error;
                lock (errorOutput)
                {
                    error = errorOutput.ToString();
                }

                UnityEngine.Debug.LogError("Windows text-to-speech failed: " + error);
            }

            process.Dispose();
        });
        UnityEngine.Debug.Log("[Windows Editor TTS] Speech request started: " + message);
    }
#endif
}