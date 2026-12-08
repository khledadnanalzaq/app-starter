window.addEventListener('load', function () {
    const $submitBtn = document.getElementById("loginSubmitBtn");
    const $spinner = $submitBtn?.querySelector(".login-spinner");
    const $text = $submitBtn?.querySelector(".login-button-text");

    if ($submitBtn && $spinner && $text) {
        $submitBtn.disabled = false;
        $submitBtn.classList.remove("disabled");
        $spinner.classList.add("d-none");

        if (!$text.getAttribute('data-original-text')) {
            $text.setAttribute('data-original-text', $text.innerText);
        } else {
            $text.innerText = $text.getAttribute('data-original-text');
        }
    }
});

$(document).ready(function () {
    const $form = $("#loginForm");
    const $validationBox = $(".validation");
    const $submitBtn = $form.find("button[type='submit']");
    const $spinner = $submitBtn.find(".login-spinner");

    $("#UserName").focus();

    $form.on("submit", function (e) {
        e.preventDefault();
        clearValidationMessages($form);

        // Disable button and show spinner
        $submitBtn.prop("disabled", true);
        $spinner.removeClass("d-none");

        const formData = $form.serialize();

        $.ajax({
            url: '/Account/Login',
            type: 'POST',
            data: formData,
            success: function (res) {
                if (res.success) {
                    window.location.href = res.returnUrl || res.message || "/";
                } else {
                    showValidationErrors($form, res.errors || res.message);
                    resetButton();
                }
            },
            error: function (xhr) {
                handleAjaxError(xhr);
                resetButton();
            }
        });
    });

    function resetButton() {
        $submitBtn.prop("disabled", false);
        $spinner.addClass("d-none");
    }

    window.hideValidationBox = function () {
        $validationBox.addClass("d-none").empty();
    };
});

function clearValidationMessages(form) {
    form.find(".validation").empty().removeClass("d-block").addClass("d-none");
}

function showValidationErrors(form, errors) {
    let html = "";
    if (Array.isArray(errors)) {
        html += `<ul class='list-unstyled mb-0 p-3'>`;
        errors.forEach(err => {
            html += `<li>${err}</li>`;
        });
        html += `</ul>`;
    } else if (errors) {
        html = `<div class='p-3'>${errors}</div>`;
    }

    const closeBtn = `
        <button type="button" class="close-btn btn btn-icon position-absolute top-0 end-0 m-2" onclick="hideValidationBox()">
            <i class="bi bi-x fs-1 text-danger"></i>
        </button>`;

    form.find(".validation").removeClass("d-none").addClass("d-block").html(html + closeBtn);
}

function handleAjaxError(xhr) {
    try {
        const response = JSON.parse(xhr.responseText);
        if (response && response.message) {
            toastr.error(Messages.AlertMessage, response.message);
        } else {
            toastr.error(Messages.AlertMessage, Messages.NetworkError);
        }
    } catch (e) {
        toastr.error(Messages.AlertMessage, Messages.NetworkError);
    }
}
