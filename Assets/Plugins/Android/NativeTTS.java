package com.yourcompany.nativeplugin;

import android.content.Context;
import android.os.Build;
import android.speech.tts.TextToSpeech;
import android.speech.tts.Voice;
import java.util.Locale;
import java.util.Set;

public class NativeTTS {
    private static TextToSpeech tts;
    private static boolean isReady = false;
    private static float speechRate = 1.05f;
    private static float pitch = 1.38f;
    private static String preferredVoiceName = "";

    private static final String[] PREFERRED_FEMALE_TAGS = new String[] {
        "child",
        "kid",
        "en-us-x-tpf",
        "en-us-x-tpc",
        "en-us-x-sfg",
        "en-us-x-iog",
        "en-us-x-iob",
        "female",
        "samantha",
        "aria",
        "jenny",
        "zira",
        "karen",
        "victoria"
    };

    private static final String[] MALE_TAGS = new String[] {
        "#male",
        "_male",
        "-male",
        "en-us-x-tpd",
        "en-us-x-iol",
        "en-us-x-iom"
    };

    public static void init(Context context) {
        if (tts == null) {
            tts = new TextToSpeech(context.getApplicationContext(), status -> {
                if (status == TextToSpeech.SUCCESS) {
                    tts.setLanguage(Locale.US);
                    applyVoiceSettings();
                    isReady = true;
                }
            });
        } else if (isReady) {
            applyVoiceSettings();
        }
    }

    public static void setSpeechRate(float rate) {
        speechRate = Math.max(0.5f, Math.min(1.5f, rate));
        if (isReady && tts != null) {
            tts.setSpeechRate(speechRate);
        }
    }

    public static void setPitch(float newPitch) {
        pitch = Math.max(0.5f, Math.min(2.0f, newPitch));
        if (isReady && tts != null) {
            tts.setPitch(pitch);
        }
    }

    public static void setPreferredVoice(String voiceName) {
        preferredVoiceName = voiceName != null ? voiceName.trim() : "";
        if (isReady && tts != null) {
            selectGentleFemaleVoice();
        }
    }

    public static void speak(String text) {
        if (isReady && tts != null && text != null && !text.isEmpty()) {
            tts.setSpeechRate(speechRate);
            tts.setPitch(pitch);
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.LOLLIPOP) {
                tts.speak(text, TextToSpeech.QUEUE_FLUSH, null, "TTS_ID");
            } else {
                tts.speak(text, TextToSpeech.QUEUE_FLUSH, null);
            }
        }
    }

    public static void stop() {
        if (tts != null) {
            tts.stop();
        }
    }

    private static void applyVoiceSettings() {
        if (tts == null) {
            return;
        }
        tts.setSpeechRate(speechRate);
        tts.setPitch(pitch);
        selectGentleFemaleVoice();
    }

    private static void selectGentleFemaleVoice() {
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.LOLLIPOP || tts == null) {
            return;
        }

        Set<Voice> voices = tts.getVoices();
        if (voices == null || voices.isEmpty()) {
            return;
        }

        String preferredLower = preferredVoiceName.toLowerCase(Locale.ROOT);
        Voice bestVoice = null;
        int bestScore = Integer.MIN_VALUE;

        for (Voice voice : voices) {
            if (voice == null || voice.getLocale() == null) {
                continue;
            }

            Locale locale = voice.getLocale();
            String lang = locale.getLanguage();
            if (lang == null || !lang.equalsIgnoreCase("en")) {
                continue;
            }

            String nameLower = voice.getName() != null
                ? voice.getName().toLowerCase(Locale.ROOT)
                : "";

            int score = 0;

            if (!preferredLower.isEmpty() && nameLower.contains(preferredLower)) {
                score += 1000;
            }

            if ("US".equalsIgnoreCase(locale.getCountry())) {
                score += 20;
            }

            boolean hasFemaleTag = false;
            for (int i = 0; i < PREFERRED_FEMALE_TAGS.length; i++) {
                if (nameLower.contains(PREFERRED_FEMALE_TAGS[i])) {
                    hasFemaleTag = true;
                    score += 100 - i;
                    break;
                }
            }

            if (!hasFemaleTag) {
                for (String maleTag : MALE_TAGS) {
                    if (nameLower.contains(maleTag)) {
                        score -= 100;
                        break;
                    }
                }
            }

            if (!voice.isNetworkConnectionRequired()) {
                score += 15;
            }

            int quality = voice.getQuality();
            if (quality >= Voice.QUALITY_VERY_HIGH) {
                score += 20;
            } else if (quality >= Voice.QUALITY_HIGH) {
                score += 10;
            }

            if (score > bestScore) {
                bestScore = score;
                bestVoice = voice;
            }
        }

        if (bestVoice != null) {
            tts.setVoice(bestVoice);
        }
    }
}