// Settings screen: saves the whole form with one AJAX call (saveOrUpdate is in General.js).
$(function () {
    $("#settingsForm").on("submit", function (e) {
        e.preventDefault();
        const form = $(this);

        saveOrUpdate("/Admin/SiteSetting/Save", form.serialize(), form)
            .catch(function () { /* the error is already shown on the form */ });
    });
});
