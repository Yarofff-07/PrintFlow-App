// Accept both a comma and a point as the decimal separator, like DecimalModelBinder on the server.
(function ($) {
    const toNumber = value => {
        const text = value.replace(/\s/g, '').replace(',', '.');
        return /^-?\d+(\.\d+)?$/.test(text) ? Number(text) : NaN;
    };

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || !isNaN(toNumber(value));
    };

    $.validator.methods.range = function (value, element, [min, max]) {
        const number = toNumber(value);
        return this.optional(element) || (number >= Number(min) && number <= Number(max));
    };
})(jQuery);
