package de.pugling.app;

import android.app.Activity;
import android.app.DownloadManager;
import android.content.ActivityNotFoundException;
import android.content.ClipData;
import android.content.ContentValues;
import android.content.Intent;
import android.graphics.Bitmap;
import android.net.Uri;
import android.os.Bundle;
import android.os.Environment;
import android.provider.MediaStore;
import android.webkit.URLUtil;
import android.webkit.ValueCallback;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceError;
import android.webkit.WebResourceRequest;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Toast;

/**
 * Pugling as an app of its own: a WebView that shows the web app from the home server. It exists so that Family Link
 * can keep Chrome blocked while Pugling stays allowed - the installed PWA is a Chrome window and dies with Chrome.
 */
public final class MainActivity extends Activity {
    private static final int FILE_REQUEST = 1;
    private static final String STATE_PENDING_PHOTO = "pendingPhoto";

    private static final String OFFLINE_PAGE =
        "<!doctype html><html lang='de'><meta name='viewport' content='width=device-width,initial-scale=1'>"
        + "<body style='background:#0f1030;color:#fff;font-family:sans-serif;text-align:center;padding:48px 24px'>"
        + "<h1>Pugling ist gerade nicht erreichbar</h1>"
        + "<p>Ist das Handy im WLAN oder mit Tailscale verbunden? Läuft der Rechner zu Hause?</p>"
        + "<p><a href='%s' style='display:inline-block;margin-top:24px;padding:14px 28px;border-radius:12px;"
        + "background:#ffd24a;color:#0f1030;text-decoration:none;font-weight:bold'>Nochmal versuchen</a></p>"
        + "</body></html>";

    private final Uri start = Uri.parse(Config.START_URL);
    private WebView web;
    private Speech speech;
    private ValueCallback<Uri[]> pendingFiles;
    private Uri pendingPhoto;
    /** The offline page is on screen: back leaves the app instead of retrying the failed address. */
    private boolean offline;
    /** The main-frame load that is running has failed; its "finished" callback must not count as a success. */
    private boolean loadFailed;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        WebView.setWebContentsDebuggingEnabled(Config.DEBUG);
        web = new WebView(this);
        setContentView(web);

        WebSettings settings = web.getSettings();
        settings.setJavaScriptEnabled(true);
        // The session token and the seen-markers live in localStorage.
        settings.setDomStorageEnabled(true);

        speech = new Speech(this, web);
        web.addJavascriptInterface(speech, "PuglingNative");
        web.setWebViewClient(new Pages());
        web.setWebChromeClient(new Chooser());
        web.setDownloadListener((url, userAgent, disposition, mime, length) -> download(url, disposition, mime));

        if (savedInstanceState != null) pendingPhoto = savedInstanceState.getParcelable(STATE_PENDING_PHOTO);
        if (savedInstanceState == null || web.restoreState(savedInstanceState) == null) web.loadUrl(Config.START_URL);
    }

    @Override
    protected void onSaveInstanceState(Bundle outState) {
        super.onSaveInstanceState(outState);
        web.saveState(outState);
        // The camera often pushes this app out of memory; the prepared gallery row must survive that.
        outState.putParcelable(STATE_PENDING_PHOTO, pendingPhoto);
    }

    @Override
    protected void onDestroy() {
        speech.shutdown();
        web.destroy();
        super.onDestroy();
    }

    @Override
    public void onBackPressed() {
        // Behind the offline page lies only the failed address: going back would fail again and never leave the app.
        if (!offline && web.canGoBack()) web.goBack();
        else super.onBackPressed();
    }

    /** True for addresses on the home server; everything else stays unreachable from inside the app. */
    private boolean isHome(Uri uri) {
        if (!start.getHost().equalsIgnoreCase(uri.getHost())) return false;
        // A server that upgrades http to https is still the home server.
        if ("http".equalsIgnoreCase(start.getScheme()) && "https".equalsIgnoreCase(uri.getScheme())) return true;
        return start.getScheme().equalsIgnoreCase(uri.getScheme()) && port(start) == port(uri);
    }

    /** The port an address really uses: ":443" spelled out is the same place as no port on https. */
    private static int port(Uri uri) {
        if (uri.getPort() != -1) return uri.getPort();
        return "https".equalsIgnoreCase(uri.getScheme()) ? 443 : 80;
    }

    private final class Pages extends WebViewClient {
        @Override
        public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest request) {
            // Foreign links are dropped, not handed to a browser: the app must not become a way around the blocked Chrome.
            return !isHome(request.getUrl());
        }

        @Override
        public void onPageStarted(WebView view, String url, Bitmap favicon) {
            if (isHome(Uri.parse(url))) loadFailed = false;
        }

        @Override
        public void onPageFinished(WebView view, String url) {
            // A failed load reports "finished" too, hence the flag.
            if (!offline || loadFailed || !isHome(Uri.parse(url))) return;
            offline = false;
            // Drops the offline page and the failed attempts, so back leaves the app from the start page again.
            view.clearHistory();
        }

        @Override
        public void onReceivedError(WebView view, WebResourceRequest request, WebResourceError error) {
            if (!request.isForMainFrame()) return;
            loadFailed = true;
            offline = true;
            view.loadDataWithBaseURL(null, String.format(OFFLINE_PAGE, Config.START_URL), "text/html", "utf-8", null);
        }
    }

    private final class Chooser extends WebChromeClient {
        @Override
        public boolean onShowFileChooser(WebView view, ValueCallback<Uri[]> callback, FileChooserParams params) {
            // A callback that never gets an answer blocks the page's file input for good.
            finishChooser(null);
            pendingFiles = callback;

            boolean images = false;
            for (String type : params.getAcceptTypes()) images |= type.startsWith("image/");

            Intent pick = new Intent(Intent.ACTION_GET_CONTENT).addCategory(Intent.CATEGORY_OPENABLE);
            pick.setType(images ? "image/*" : "*/*");
            pick.putExtra(Intent.EXTRA_ALLOW_MULTIPLE, params.getMode() == FileChooserParams.MODE_OPEN_MULTIPLE);
            Intent chooser = Intent.createChooser(pick, null);
            if (images) offerCamera(chooser);

            try {
                startActivityForResult(chooser, FILE_REQUEST);
            } catch (ActivityNotFoundException e) {
                finishChooser(null);
            }
            return true;
        }
    }

    /** Adds "take a photo" to the chooser; the homework photo (B-763) is usually taken on the spot. */
    private void offerCamera(Intent chooser) {
        ContentValues values = new ContentValues();
        values.put(MediaStore.Images.Media.DISPLAY_NAME, "pugling-" + System.currentTimeMillis() + ".jpg");
        values.put(MediaStore.Images.Media.MIME_TYPE, "image/jpeg");
        try {
            // An own row in the gallery needs no storage permission and no FileProvider.
            pendingPhoto = getContentResolver().insert(MediaStore.Images.Media.EXTERNAL_CONTENT_URI, values);
        } catch (RuntimeException e) {
            pendingPhoto = null;
        }
        if (pendingPhoto == null) return;

        Intent camera = new Intent(MediaStore.ACTION_IMAGE_CAPTURE);
        camera.putExtra(MediaStore.EXTRA_OUTPUT, pendingPhoto);
        camera.setClipData(ClipData.newRawUri("", pendingPhoto));
        camera.addFlags(Intent.FLAG_GRANT_WRITE_URI_PERMISSION | Intent.FLAG_GRANT_READ_URI_PERMISSION);
        chooser.putExtra(Intent.EXTRA_INITIAL_INTENTS, new Intent[] { camera });
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode != FILE_REQUEST) return;
        if (resultCode != RESULT_OK) {
            finishChooser(null);
            return;
        }

        ClipData clip = data == null ? null : data.getClipData();
        if (pendingFiles == null) {
            // The app was killed while the chooser was open and the page has reloaded: nobody is left to take the file.
            boolean fromCamera = (clip == null || clip.getItemCount() == 0) && (data == null || data.getData() == null);
            // A photo just taken stays in the gallery, where the child can pick it; an unused row is removed.
            if (fromCamera) pendingPhoto = null;
            finishChooser(null);
            Toast.makeText(this, R.string.choose_again, Toast.LENGTH_LONG).show();
            return;
        }
        if (clip != null && clip.getItemCount() > 0) {
            Uri[] picked = new Uri[clip.getItemCount()];
            for (int i = 0; i < picked.length; i++) picked[i] = clip.getItemAt(i).getUri();
            finishChooser(picked);
        } else if (data != null && data.getData() != null) {
            finishChooser(new Uri[] { data.getData() });
        } else if (pendingPhoto != null) {
            // The camera answers without data: the picture is in the row prepared for it.
            Uri photo = pendingPhoto;
            pendingPhoto = null;
            finishChooser(new Uri[] { photo });
        } else {
            finishChooser(null);
        }
    }

    private void finishChooser(Uri[] result) {
        if (pendingPhoto != null) {
            // The camera was offered but not used: without this an empty picture would stay in the gallery.
            getContentResolver().delete(pendingPhoto, null, null);
            pendingPhoto = null;
        }
        if (pendingFiles != null) pendingFiles.onReceiveValue(result);
        pendingFiles = null;
    }

    /** A WebView cannot store files itself; the system's download manager does it (the tower game's APK). */
    private void download(String url, String disposition, String mime) {
        Uri uri = Uri.parse(url);
        if (!isHome(uri)) return;
        DownloadManager.Request request = new DownloadManager.Request(uri);
        request.setMimeType(mime);
        request.setNotificationVisibility(DownloadManager.Request.VISIBILITY_VISIBLE_NOTIFY_COMPLETED);
        request.setDestinationInExternalPublicDir(Environment.DIRECTORY_DOWNLOADS, URLUtil.guessFileName(url, disposition, mime));
        getSystemService(DownloadManager.class).enqueue(request);
        Toast.makeText(this, R.string.download_started, Toast.LENGTH_LONG).show();
    }
}
