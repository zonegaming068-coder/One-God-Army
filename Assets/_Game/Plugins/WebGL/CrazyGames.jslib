// Bridge to the CrazyGames HTML5 SDK (v3), loaded by the CrazyGames copy of the page (Editor/WebPageBuilder.cs).
// Everything is a no-op on other sites, where the SDK script is not there.
mergeInto(LibraryManager.library, {
  OGA_CG_Active: function () {
    try {
      var s = window.CrazyGames && window.CrazyGames.SDK;
      return (window.OGA_CG_READY && s && (s.environment === 'crazygames' || s.environment === 'local')) ? 1 : 0;
    } catch (e) { return 0; }
  },
  OGA_CG_Gameplay: function (on) {
    try {
      var g = window.CrazyGames.SDK.game;
      if (on) g.gameplayStart(); else g.gameplayStop();
    } catch (e) { console.warn('CrazyGames gameplay event failed', e); }
  },
  OGA_CG_SetItem: function (keyPtr, valuePtr) {
    try { window.CrazyGames.SDK.data.setItem(UTF8ToString(keyPtr), UTF8ToString(valuePtr)); return 1; }
    catch (e) { console.warn('CrazyGames save failed', e); return 0; }
  },
  // the CrazyGames username, read by the page at start (null for guests)
  OGA_CG_UserName: function () {
    var v = window.OGA_CG_USER;
    if (!v) return 0;
    var n = lengthBytesUTF8(v) + 1, p = _malloc(n);
    stringToUTF8(v, p, n);
    return p;
  },
  OGA_CG_ShowLogin: function () {
    try {
      window.CrazyGames.SDK.user.showAuthPrompt().catch(function (e) { console.warn('CrazyGames login prompt', e); });
    } catch (e) { console.warn('CrazyGames login prompt failed', e); }
  },
  // a video ad: done(1) when it finished, done(0) when it failed or was not filled (no reward then)
  OGA_CG_RequestAd: function (typePtr, done) {
    var type = UTF8ToString(typePtr), called = false;
    var finish = function (ok) { if (called) return; called = true; {{{ makeDynCall('vi', 'done') }}}(ok); };
    try {
      window.CrazyGames.SDK.ad.requestAd(type, {
        adStarted: function () {},
        adFinished: function () { finish(1); },
        adError: function (e) { console.warn('CrazyGames ad', type, e); finish(0); }
      });
    } catch (e) { console.warn('CrazyGames ad failed', e); finish(0); }
  },
  OGA_CG_GetItem: function (keyPtr) {
    var v = null;
    try { v = window.CrazyGames.SDK.data.getItem(UTF8ToString(keyPtr)); } catch (e) { console.warn('CrazyGames load failed', e); }
    if (v === null || v === undefined) return 0;
    var n = lengthBytesUTF8(v) + 1, p = _malloc(n);
    stringToUTF8(v, p, n);
    return p;
  }
});
