mergeInto(LibraryManager.library, {
    ClipboardBridge_Copy__deps: ['$UTF8ToString'],
    // execCommand, not navigator.clipboard: itch's iframe does not delegate clipboard-write.
    // Unity's own window copy listener runs first; this one is added later, so its text wins.
    ClipboardBridge_Copy: function (textPtr) {
        var text = UTF8ToString(textPtr);
        var onCopy = function (event) {
            event.clipboardData.setData('text/plain', text);
            event.preventDefault();
        };
        window.addEventListener('copy', onCopy);
        try {
            return document.execCommand('copy') ? 1 : 0;
        } finally {
            window.removeEventListener('copy', onCopy);
        }
    }
});
