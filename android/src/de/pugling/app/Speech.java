package de.pugling.app;

import android.content.Context;
import android.speech.tts.TextToSpeech;
import android.webkit.JavascriptInterface;
import android.webkit.WebView;

import org.json.JSONArray;

import java.util.Locale;
import java.util.Set;

/**
 * The device's speech output, offered to the page as {@code window.PuglingNative}. Android's WebView has no
 * {@code speechSynthesis}; the web app builds one on top of these three methods (frontend/src/lib/nativeSpeech.ts).
 */
final class Speech implements TextToSpeech.OnInitListener {
    private final WebView web;
    private final TextToSpeech tts;
    private volatile boolean ready;

    Speech(Context context, WebView web) {
        this.web = web;
        this.tts = new TextToSpeech(context.getApplicationContext(), this);
    }

    @Override
    public void onInit(int status) {
        ready = status == TextToSpeech.SUCCESS;
        // The engine starts asynchronously: a page that asked too early is told to ask again.
        web.post(() -> web.evaluateJavascript("window.dispatchEvent(new Event('pugling-voices'))", null));
    }

    /** JSON array of the language tags the engine can speak; empty while the engine is still starting. */
    @JavascriptInterface
    public String voices() {
        JSONArray tags = new JSONArray();
        if (!ready) return tags.toString();
        try {
            Set<Locale> locales = tts.getAvailableLanguages();
            if (locales != null) for (Locale locale : locales) tags.put(locale.toLanguageTag());
        } catch (RuntimeException e) {
            // Some engines throw here instead of returning nothing; no voices means no speak button.
        }
        return tags.toString();
    }

    @JavascriptInterface
    public void speak(String text, String lang) {
        if (!ready || text == null || lang == null) return;
        tts.setLanguage(Locale.forLanguageTag(lang));
        // QUEUE_FLUSH: a second tap starts over instead of queueing behind the running utterance.
        tts.speak(text, TextToSpeech.QUEUE_FLUSH, null, "pugling");
    }

    @JavascriptInterface
    public void stop() {
        if (ready) tts.stop();
    }

    void shutdown() {
        tts.shutdown();
    }
}
