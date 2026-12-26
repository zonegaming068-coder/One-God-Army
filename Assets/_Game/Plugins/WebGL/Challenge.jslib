// Friend challenge links. On CrazyGames the SDK makes and reads invite links; elsewhere the page's own address
// gets ?challenge=..&from=.. added. The share sheet needs a real user gesture, so it runs on the next pointer-up.
mergeInto(LibraryManager.library, {
  OGA_InviteLink: function (wavePtr, fromPtr) {
    var wave = UTF8ToString(wavePtr), from = UTF8ToString(fromPtr), url = '';
    try {
      var s = window.CrazyGames && window.CrazyGames.SDK;
      if (window.OGA_CG_READY && s && s.game && s.game.inviteLink) url = s.game.inviteLink({ challenge: wave, from: from });
    } catch (e) { console.warn('invite link', e); }
    if (!url) {
      var u = new URL(location.href);
      u.searchParams.set('challenge', wave);
      u.searchParams.set('from', from);
      url = u.toString();
    }
    var n = lengthBytesUTF8(url) + 1, p = _malloc(n);
    stringToUTF8(url, p, n);
    return p;
  },
  OGA_InviteParam: function (namePtr) {
    var name = UTF8ToString(namePtr), v = null;
    try {
      var s = window.CrazyGames && window.CrazyGames.SDK;
      if (window.OGA_CG_READY && s && s.game && s.game.getInviteParam) v = s.game.getInviteParam(name);
    } catch (e) { console.warn('invite param', e); }
    if (!v) { try { v = new URLSearchParams(location.search).get(name); } catch (e) { } }
    if (!v) return 0;
    var n = lengthBytesUTF8(v) + 1, p = _malloc(n);
    stringToUTF8(v, p, n);
    return p;
  },
  OGA_ArmShareLink: function (textPtr, urlPtr) {
    var text = UTF8ToString(textPtr), url = UTF8ToString(urlPtr);
    var fire = function () {
      document.removeEventListener('pointerup', fire, true);
      document.removeEventListener('touchend', fire, true);
      var copy = function () {
        try { navigator.clipboard.writeText(text + ' ' + url); } catch (e) { console.warn('copy failed', e); }
      };
      try {
        if (navigator.share) navigator.share({ text: text, url: url, title: 'One God Army' }).catch(copy);
        else copy();
      } catch (e) { copy(); }
    };
    document.addEventListener('pointerup', fire, true);
    document.addEventListener('touchend', fire, true);
  }
});
