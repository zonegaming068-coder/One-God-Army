// Share a battle picture from the browser. The share sheet needs a real user gesture, so the C# side arms it on
// pointer-down and the share runs on the next pointer-up / touch-end, inside the browser's own event handler.
mergeInto(LibraryManager.library, {
  OGA_ArmShare: function (b64Ptr, textPtr, namePtr) {
    var b64 = UTF8ToString(b64Ptr), text = UTF8ToString(textPtr), name = UTF8ToString(namePtr);
    var fire = function () {
      document.removeEventListener('pointerup', fire, true);
      document.removeEventListener('touchend', fire, true);
      try {
        var bin = atob(b64), arr = new Uint8Array(bin.length);
        for (var i = 0; i < bin.length; i++) arr[i] = bin.charCodeAt(i);
        var file = new File([arr], name, { type: 'image/jpeg' });
        if (navigator.canShare && navigator.canShare({ files: [file] })) {
          navigator.share({ files: [file], text: text, title: 'One God Army' }).catch(function () {});
        } else if (navigator.share) {
          navigator.share({ text: text, title: 'One God Army', url: location.href }).catch(function () {});
        } else {
          var a = document.createElement('a');
          a.href = URL.createObjectURL(file); a.download = name;
          document.body.appendChild(a); a.click();
          setTimeout(function () { URL.revokeObjectURL(a.href); a.remove(); }, 3000);
        }
      } catch (e) { console.warn('share failed', e); }
    };
    document.addEventListener('pointerup', fire, true);
    document.addEventListener('touchend', fire, true);
  }
});
