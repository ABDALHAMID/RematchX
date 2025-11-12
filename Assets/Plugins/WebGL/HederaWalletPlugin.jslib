mergeInto(LibraryManager.library, {
    ExecuteJavaScript: function(jsCodePtr) {
        var jsCode = UTF8ToString(jsCodePtr);
        try {
            eval(jsCode);
        } catch (error) {
            console.error("JavaScript execution error:", error);
            if (window.unityWalletCallback) {
                window.unityWalletCallback('error:' + error.message);
            }
        }
    }
});