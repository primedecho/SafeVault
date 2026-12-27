(function () {
    if (!window.jQuery || !jQuery.validator) {
        return;
    }

    jQuery.validator.addMethod("strictemail", function (value, element) {
        if (this.optional(element)) {
            return true;
        }

        if (/\s/.test(value) || value.indexOf("<") !== -1 || value.indexOf(">") !== -1) {
            return false;
        }

        var separatorIndex = value.lastIndexOf("@");
        if (separatorIndex <= 0 || separatorIndex !== value.indexOf("@") || separatorIndex === value.length - 1) {
            return false;
        }

        var localPart = value.substring(0, separatorIndex);
        var domain = value.substring(separatorIndex + 1);

        if (localPart.charAt(0) === "." || localPart.charAt(localPart.length - 1) === "." || localPart.indexOf("..") !== -1) {
            return false;
        }

        if (domain.indexOf(".") === -1 || domain.charAt(0) === "." || domain.charAt(domain.length - 1) === "." || domain.indexOf("..") !== -1) {
            return false;
        }

        return true;
    });

    jQuery.validator.unobtrusive.adapters.addBool("strictemail");
})();
