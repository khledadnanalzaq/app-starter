document.addEventListener('DOMContentLoaded', function () {
    const buttons = document.querySelectorAll('.wait-for-load');

    buttons.forEach(btn => {
        // حفظ النص الأصلي لزر
        btn.setAttribute('data-original-text', btn.innerHTML);
        btn.innerHTML = `<span class="spinner-border spinner-border-sm me-1"></span> <span class="fs-5 fw-bolder">${Messages.Loading}</span>`;

        // تعطيل الزر مؤقتًا
        btn.disabled = true;
    });
});

window.addEventListener('load', function () {
    const buttons = document.querySelectorAll('.wait-for-load');

    buttons.forEach(btn => {
        // استرجاع النص الأصلي
        const originalText = btn.getAttribute('data-original-text');
        if (originalText) btn.innerHTML = originalText;

        // تفعيل الزر
        btn.disabled = false;
        btn.classList.remove('disabled');
    });
});
