// A box to paste a save into: a browser does not let a game read the clipboard by itself.
mergeInto(LibraryManager.library, {
  BttbPaste: function (to, head, yes, no) {
    var name = UTF8ToString(to), old = document.getElementById('bttb-paste'); if (old) old.remove();
    var host = document.fullscreenElement; if (host && host.tagName === 'CANVAS') { try { document.exitFullscreen(); } catch (e) {} host = null; } if (!host) host = document.body;
    var veil = document.createElement('div'); veil.id = 'bttb-paste'; veil.style.cssText = 'position:fixed;left:0;top:0;right:0;bottom:0;z-index:999;display:flex;align-items:center;justify-content:center;background:rgba(23,13,8,.6);touch-action:auto';
    var box = document.createElement('div'); box.style.cssText = 'box-sizing:border-box;width:min(520px,92vw);padding:18px;background:#f6e7c4;color:#2c1c14;border:2px solid #5c2f16;border-radius:6px;font:600 18px/1.3 sans-serif;text-align:center'; box.appendChild(document.createTextNode(UTF8ToString(head)));
    var area = document.createElement('textarea'); area.spellcheck = false; area.setAttribute('autocomplete', 'off'); area.setAttribute('aria-label', UTF8ToString(head)); area.style.cssText = 'box-sizing:border-box;display:block;width:100%;height:min(150px,30vh);margin:12px 0;padding:8px;font:16px monospace;background:#fffaeb;color:#2c1c14;border:1.5px solid #5c2f16;border-radius:4px;resize:none;user-select:text;-webkit-user-select:text'; box.appendChild(area);
    function done(s) { veil.remove(); try { var c = Module['canvas']; if (c) c.focus(); } catch (e) {} try { SendMessage(name, 'Pasted', s); } catch (e) {} }
    function button(t, f, strong) { var b = document.createElement('button'); b.type = 'button'; b.textContent = t; b.style.cssText = 'min-height:44px;margin:0 6px;padding:8px 18px;font:600 17px sans-serif;color:#2c1c14;border:1.5px solid #5c2f16;border-radius:5px;cursor:pointer;background:' + (strong ? '#e9a74a' : '#efd9a8'); b.addEventListener('click', f); box.appendChild(b); }
    button(UTF8ToString(no), function () { done(''); }, false); button(UTF8ToString(yes), function () { done(area.value); }, true);
    ['keydown', 'keyup', 'keypress', 'pointerdown', 'pointermove', 'pointerup', 'mousedown', 'mousemove', 'mouseup', 'touchstart', 'touchmove', 'touchend', 'wheel', 'paste', 'copy', 'contextmenu'].forEach(function (k) { veil.addEventListener(k, function (e) { e.stopPropagation(); if (k === 'keydown' && e.key === 'Escape') done(''); }); });
    veil.appendChild(box); host.appendChild(veil); area.focus();
  }
});
