// İstemci tarafı doğrulama eklentileri (jQuery Validation + Unobtrusive).
// _ValidationScriptsPartial içinde jquery.validate'ten SONRA yüklenir.
(function ($) {
    if (!$ || !$.validator) return;

    // 1) Türkçe ondalık ayırıcı: uygulama tr-TR kültüründe çalıştığı için ücret "1500,50" yazılır.
    //    Nokta sunucuda binlik ayırıcı sayılacağından yalnızca virgül kabul edilir.
    var toNumber = function (value) {
        return parseFloat(String(value).replace(/\s/g, '').replace(',', '.'));
    };

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?\d+(,\d+)?$/.test(String(value).replace(/\s/g, ''));
    };

    $.validator.methods.range = function (value, element, param) {
        var n = toNumber(value);
        return this.optional(element) || (!isNaN(n) && n >= param[0] && n <= param[1]);
    };

    // 2) [TimeAfter] kuralı: bir saat alanı diğerinden sonra olmalı (Kapanış > Açılış, Bitiş > Başlangıç).
    //    <input type="time"> değeri "HH:mm" biçiminde olduğundan metin karşılaştırması yeterlidir.
    $.validator.addMethod('timeafter', function (value, element, other) {
        var otherValue = $(other).val();
        if (!value || !otherValue) return true;
        return value.substring(0, 5) > otherValue.substring(0, 5);
    });

    $.validator.unobtrusive.adapters.add('timeafter', ['other'], function (options) {
        var otherName = options.params.other.replace('*.', '');
        var name = options.element.name;
        var prefix = name.substring(0, name.lastIndexOf('.') + 1);
        var other = $(options.form).find(':input[name="' + prefix + otherName + '"]')[0];

        options.rules.timeafter = other;
        options.messages.timeafter = options.message;

        // Başlangıç saati değişince bitiş saati yeniden kontrol edilsin.
        $(other).on('change', function () {
            if ($(options.element).val()) $(options.element).valid();
        });
    });
})(window.jQuery);
