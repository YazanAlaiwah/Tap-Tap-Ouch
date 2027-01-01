mergeInto(LibraryManager.library, {
  // On a phone this opens the share menu, and on a computer it copies the text.
  // Tells the game afterwards: 0 nothing worked, 1 copied, 2 shared.
  TapTapOuchShare: function (textPointer, done) {
    var text = UTF8ToString(textPointer);
    function tell(how) { {{{ makeDynCall('vi', 'done') }}}(how); }

    // Works where the web site around the game doesn't allow the new way.
    function copyTheOldWay() {
      var area = document.createElement("textarea"), before = document.activeElement, copied = false;
      area.value = text;
      area.style.position = "fixed";
      area.style.opacity = "0";
      document.body.appendChild(area);
      area.select();
      try { copied = document.execCommand("copy"); } catch (error) { }
      area.remove();
      if (before) before.focus();
      return copied;
    }

    function copy() {
      if (!navigator.clipboard || !navigator.clipboard.writeText) return tell(copyTheOldWay() ? 1 : 0);
      navigator.clipboard.writeText(text).then(function () { tell(1); }, function () { tell(copyTheOldWay() ? 1 : 0); });
    }

    var finger = window.matchMedia && window.matchMedia("(pointer: coarse)").matches;
    if (!finger || !navigator.share) return copy();
    navigator.share({ text: text }).then(function () { tell(2); }, function (error) {
      // The player closed the menu.
      if (error && error.name === "AbortError") tell(2); else copy();
    });
  }
});
