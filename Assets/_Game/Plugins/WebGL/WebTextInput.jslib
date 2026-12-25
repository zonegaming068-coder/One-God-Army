// Text entry for phones in the browser: Unity's own text fields can't open the iPhone keyboard, so a real HTML input
// is shown over the game and focused inside the tap itself (iOS only opens the keyboard during a user gesture).
mergeInto(LibraryManager.library, {
  OGA_Input_IsMobile: function () {
    var ua = navigator.userAgent || '';
    return (/iPhone|iPad|iPod|Android/i.test(ua) || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1)) ? 1 : 0;
  },
  OGA_Input_Begin: function (valuePtr, password, maxLen, hintPtr) {
    var st = window.OGA_INPUT || (window.OGA_INPUT = {});
    st.pending = { value: UTF8ToString(valuePtr), pw: !!password, max: maxLen, hint: UTF8ToString(hintPtr) };
    if (st.hooked) return;
    st.hooked = true;
    var open = function (e) {
      if (!st.pending) return;
      // touch: stop the browser's follow-up mouse events, which would give the focus back to the game canvas
      if (e && e.type === 'touchend' && e.cancelable) e.preventDefault();
      var p = st.pending; st.pending = null;
      var el = st.el;
      if (!el) {
        el = document.createElement('input');
        el.style.cssText = 'position:fixed;left:50%;top:12%;transform:translateX(-50%);width:80%;max-width:420px;box-sizing:border-box;' +
          'font:600 20px Segoe UI,Arial,sans-serif;padding:14px 16px;border-radius:12px;border:3px solid #ffd24a;background:#0b0720;color:#fff;' +
          'z-index:20;outline:none;box-shadow:0 0 30px rgba(255,200,80,.5);display:none;';
        el.autocomplete = 'off'; el.spellcheck = false;
        el.setAttribute('autocapitalize', 'off'); el.setAttribute('autocorrect', 'off');
        document.body.appendChild(el);
        st.el = el;
        el.addEventListener('input', function () { st.value = el.value; });
        el.addEventListener('keydown', function (e) { if (e.key === 'Enter') { st.submit = true; el.blur(); } });
        el.addEventListener('blur', function () {
          // the game canvas grabs the focus right after the tap that opened the box: take it back once
          if (Date.now() - st.openedAt < 600) { setTimeout(function () { el.focus(); }, 0); return; }
          st.done = true; el.style.display = 'none';
        });
      }
      el.type = p.pw ? 'password' : 'text';
      el.maxLength = p.max;
      el.placeholder = p.hint;
      el.value = p.value;
      st.value = p.value; st.done = false; st.submit = false;
      el.style.display = 'block';
      st.openedAt = Date.now();
      el.focus();
    };
    document.addEventListener('touchend', open, true);
    document.addEventListener('mouseup', open, true);
  },
  OGA_Input_Value: function () {
    var st = window.OGA_INPUT; var v = (st && st.value) || '';
    var n = lengthBytesUTF8(v) + 1, p = _malloc(n);
    stringToUTF8(v, p, n);
    return p;
  },
  // 0 = still typing, 1 = closed, 2 = closed with Enter
  OGA_Input_State: function () {
    var st = window.OGA_INPUT;
    if (!st || !st.done) return 0;
    st.done = false;
    var r = st.submit ? 2 : 1; st.submit = false;
    return r;
  }
});
