package com.kamoda.oyun;

import android.app.Activity;
import android.net.Uri;
import android.os.Bundle;
import android.view.View;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.RenderProcessGoneDetail;
import android.webkit.ValueCallback;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.util.HashMap;
import java.util.Locale;
import java.util.Map;

/** KAMODA on a phone: one full-screen page that shows the packed game and nothing else. */
public class Oyun extends Activity {
  /** An address that exists nowhere (".invalid" is reserved for that): every request to it is answered from the package. */
  static final String HOST = "kamoda.invalid";
  static final Map<String, String> TYPES = new HashMap<>();
  static {
    String[] t = {"html", "text/html", "js", "text/javascript", "mjs", "text/javascript", "css", "text/css", "json", "application/json", "txt", "text/plain", "svg", "image/svg+xml", "png", "image/png", "webp", "image/webp", "jpg", "image/jpeg", "ico", "image/x-icon", "woff2", "font/woff2", "wasm", "application/wasm", "mp3", "audio/mpeg", "ogg", "audio/ogg", "wav", "audio/wav"};
    for (int i = 0; i < t.length; i += 2) TYPES.put(t[i], t[i + 1]);
  }

  private WebView page;
  private String rules = "default-src 'self'";

  @Override protected void onCreate(Bundle b) {
    super.onCreate(b);
    getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON | WindowManager.LayoutParams.FLAG_FULLSCREEN);
    try (InputStream in = getAssets().open("kurallar.txt")) { // what the page may load, written when the package was made
      byte[] a = new byte[in.available()];
      int n = 0, k;
      while (n < a.length && (k = in.read(a, n, a.length - n)) > 0) n += k;
      rules = new String(a, 0, n, "UTF-8").trim();
    } catch (IOException e) { /* the strict rule above stays */ }
    open();
  }

  private void open() {
    page = new WebView(this);
    page.setBackgroundColor(0xff446a61);
    page.setOverScrollMode(View.OVER_SCROLL_NEVER);
    page.setVerticalScrollBarEnabled(false);
    page.setHorizontalScrollBarEnabled(false);
    page.setHapticFeedbackEnabled(false);
    page.setOnLongClickListener(new View.OnLongClickListener() { // a finger that rests on a button is no wish to mark text
      @Override public boolean onLongClick(View v) { return true; }
    });
    WebSettings s = page.getSettings();
    s.setJavaScriptEnabled(true);
    s.setDomStorageEnabled(true);
    s.setMediaPlaybackRequiresUserGesture(false);
    s.setAllowFileAccess(false);
    s.setAllowContentAccess(false);
    s.setSupportZoom(false);
    s.setUseWideViewPort(true);
    s.setTextZoom(100);
    page.addJavascriptInterface(new Program(), "KORADA_APP");
    page.setWebViewClient(new Client());
    setContentView(page);
    full();
    page.loadUrl("https://" + HOST + "/index.html");
  }

  /** The one thing the game may ask of the program round it, see korada/js/core/host.js. */
  public class Program {
    @JavascriptInterface public void quit() {
      runOnUiThread(new Runnable() {
        @Override public void run() { finishAndRemoveTask(); }
      });
    }
  }

  private class Client extends WebViewClient {
    @Override public WebResourceResponse shouldInterceptRequest(WebView v, WebResourceRequest r) {
      return HOST.equals(r.getUrl().getHost()) ? serve(r.getUrl()) : null; // null: the network, for the online server
    }
    @SuppressWarnings("deprecation")
    @Override public boolean shouldOverrideUrlLoading(WebView v, String url) { return !HOST.equals(Uri.parse(url).getHost()); }
    /* since Android 7; the library used for compiling is older */
    public boolean shouldOverrideUrlLoading(WebView v, WebResourceRequest r) { return !HOST.equals(r.getUrl().getHost()); }
    /* since Android 8: the page has died, most often for want of memory. The game has been saved, it opens again */
    public boolean onRenderProcessGone(WebView v, RenderProcessGoneDetail d) {
      if (v == page) open();
      v.destroy();
      return true;
    }
  }

  private WebResourceResponse serve(Uri u) {
    String p = u.getPath();
    if (p == null || p.equals("/") || p.isEmpty()) p = "/index.html";
    String type = TYPES.get(p.substring(p.lastIndexOf('.') + 1).toLowerCase(Locale.ROOT));
    if (type == null) type = "application/octet-stream";
    boolean text = type.startsWith("text/") || type.equals("application/json");
    Map<String, String> h = new HashMap<>();
    h.put("Cache-Control", "no-cache");
    h.put("X-Content-Type-Options", "nosniff");
    if (type.equals("text/html")) h.put("Content-Security-Policy", rules);
    try {
      if (p.contains("..")) throw new IOException();
      return new WebResourceResponse(type, text ? "utf-8" : null, 200, "OK", h, getAssets().open("oyun" + p));
    } catch (IOException e) {
      return new WebResourceResponse("text/plain", "utf-8", 404, "Not Found", h, new ByteArrayInputStream(new byte[0]));
    }
  }

  @SuppressWarnings("deprecation")
  private void full() { // no bars; they come for a moment when one swipes in from the edge
    getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_LAYOUT_STABLE | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY);
  }

  @Override public void onWindowFocusChanged(boolean has) {
    super.onWindowFocusChanged(has);
    if (has) full();
  }

  /** The back key is the Escape key of the game; on the first page it leaves the game running behind the others. */
  @SuppressWarnings("deprecation")
  @Override public void onBackPressed() {
    page.evaluateJavascript("(function(){var G=window.KORADA;return G&&G.ui&&G.ui.back()?1:0})()", new ValueCallback<String>() {
      @Override public void onReceiveValue(String v) { if (!"1".equals(v)) moveTaskToBack(true); }
    });
  }

  @Override protected void onPause() { page.onPause(); super.onPause(); }
  @Override protected void onResume() { super.onResume(); page.onResume(); full(); }
  @Override protected void onDestroy() { page.destroy(); super.onDestroy(); }
}
