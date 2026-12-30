#import <AVFoundation/AVFoundation.h>

static AVSpeechSynthesizer *s_synthesizer = nil;
static float s_speechRate = 0.52f;
static float s_pitch = 1.38f;
static NSString *s_preferredVoice = @"";

static AVSpeechSynthesisVoice* SelectGentleFemaleVoice(void) {
    NSArray<NSString *> *preferredNames = @[
        @"Ava",
        @"Zoe",
        @"Samantha",
        @"Allison",
        @"Nicky",
        @"Karen",
        @"Moira"
    ];

    NSArray<AVSpeechSynthesisVoice *> *voices = [AVSpeechSynthesisVoice speechVoices];
    AVSpeechSynthesisVoice *bestVoice = nil;
    NSInteger bestScore = NSIntegerMin;

    for (AVSpeechSynthesisVoice *voice in voices) {
        if (![voice.language hasPrefix:@"en"]) {
            continue;
        }

        NSInteger score = 0;

        if (s_preferredVoice.length > 0 &&
            [voice.name rangeOfString:s_preferredVoice options:NSCaseInsensitiveSearch].location != NSNotFound) {
            score += 1000;
        }

        if ([voice.language isEqualToString:@"en-US"]) {
            score += 20;
        }

        if (@available(iOS 13.0, *)) {
            if (voice.gender == AVSpeechSynthesisVoiceGenderFemale) {
                score += 100;
            } else if (voice.gender == AVSpeechSynthesisVoiceGenderMale) {
                score -= 100;
            }
        }

        for (NSUInteger i = 0; i < preferredNames.count; i++) {
            if ([voice.name rangeOfString:preferredNames[i] options:NSCaseInsensitiveSearch].location != NSNotFound) {
                score += (NSInteger)(50 - i);
                break;
            }
        }

        if (@available(iOS 16.0, *)) {
            if (voice.quality == AVSpeechSynthesisVoiceQualityPremium) {
                score += 30;
            } else if (voice.quality == AVSpeechSynthesisVoiceQualityEnhanced) {
                score += 15;
            }
        } else if (voice.quality == AVSpeechSynthesisVoiceQualityEnhanced) {
            score += 15;
        }

        if (score > bestScore) {
            bestScore = score;
            bestVoice = voice;
        }
    }

    return bestVoice != nil ? bestVoice : [AVSpeechSynthesisVoice voiceWithLanguage:@"en-US"];
}

extern "C" {
    void _NativeTTS_Configure(float rate, float pitch, const char* preferredVoice) {
        if (rate >= AVSpeechUtteranceMinimumSpeechRate && rate <= AVSpeechUtteranceMaximumSpeechRate) {
            s_speechRate = rate;
        }
        if (pitch >= 0.5f && pitch <= 2.0f) {
            s_pitch = pitch;
        }
        s_preferredVoice = preferredVoice != NULL
            ? [NSString stringWithUTF8String:preferredVoice]
            : @"";
    }

    void _NativeTTS_Speak(const char* text) {
        if (text == NULL) {
            return;
        }

        NSString *speakText = [NSString stringWithUTF8String:text];
        if (speakText.length == 0) {
            return;
        }

        if (s_synthesizer == nil) {
            s_synthesizer = [[AVSpeechSynthesizer alloc] init];
        } else if (s_synthesizer.isSpeaking) {
            [s_synthesizer stopSpeakingAtBoundary:AVSpeechBoundaryImmediate];
        }

        AVSpeechUtterance *utterance = [AVSpeechUtterance speechUtteranceWithString:speakText];
        utterance.voice = SelectGentleFemaleVoice();
        utterance.rate = s_speechRate;
        utterance.pitchMultiplier = s_pitch;

        [s_synthesizer speakUtterance:utterance];
    }
}