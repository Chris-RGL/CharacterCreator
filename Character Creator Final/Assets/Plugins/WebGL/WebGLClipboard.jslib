mergeInto(LibraryManager.library, {

    CopyToClipboard: function (textPtr) {
        var text = UTF8ToString(textPtr);
        
        try {
            // Modern clipboard API (works in most browsers)
            if (navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(text).then(function() {
                    console.log('Text copied to clipboard: ' + text);
                }).catch(function(err) {
                    console.error('Failed to copy text: ', err);
                    // Fallback to execCommand if clipboard API fails
                    copyToClipboardFallback(text);
                });
            } else {
                // Fallback for older browsers
                copyToClipboardFallback(text);
            }
        } catch (error) {
            console.error('Clipboard copy error: ', error);
            copyToClipboardFallback(text);
        }

        function copyToClipboardFallback(text) {
            // Create temporary textarea
            var textArea = document.createElement("textarea");
            textArea.value = text;
            textArea.style.position = "fixed";
            textArea.style.left = "-999999px";
            textArea.style.top = "-999999px";
            document.body.appendChild(textArea);
            textArea.focus();
            textArea.select();
            
            try {
                var successful = document.execCommand('copy');
                if (successful) {
                    console.log('Text copied to clipboard (fallback): ' + text);
                } else {
                    console.error('Failed to copy text (fallback)');
                }
            } catch (err) {
                console.error('Fallback copy failed: ', err);
            }
            
            document.body.removeChild(textArea);
        }
    }

});
