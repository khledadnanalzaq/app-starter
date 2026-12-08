var serializeArrayToObject = function (form) {
    var array = $("#" + form).serializeArray();
    function assignByPath(obj, path, value) {
        if (path.length == 1) {
            obj[path[0]] = value;
            return obj;
        } else if (obj[path[0]] === undefined) {
            obj[path[0]] = {};
        }
        return assignByPath(obj[path.shift()], path, value);
    }

    var obj = {};

    $.each(array, function (i, o) {
        var n = o.name,
            v = o.value;
        path = n.replace('[', '.').replace('][', '.').replace(']', '').split('.');

        assignByPath(obj, path, v);
    });

    return JSON.stringify(obj);
};

var handleAjaxError = function (xhr) {
    try {
        const response = JSON.parse(xhr.responseText);
        if (response && response.message) {
            toastr.error(Messages.AlertMessage, response.message);
        } else {
            toastr.error(Messages.AlertMessage, Messages.NetworkError || "حدث خطأ في الاتصال بالخادم.");
        }
    } catch (e) {
        toastr.error(Messages.AlertMessage, Messages.NetworkError || "فشل الاتصال. تأكد من الشبكة وأعد المحاولة.");
    }
}

var saveOrUpdate = function (url, data, form) {
    return new Promise(function (resolve, reject) {
        $.ajax({
            url: url,
            type: 'POST',
            data: data,
            success: function (result) {
                // Clear validation messages
                form.find(".validation").empty().removeClass("d-block").addClass("d-none");

                if (result.success) {
                    toastr.success(Messages.AlertMessage, result.message);
                    resolve(result);
                } else {
                    showValidationErrors(form, result.message);
                    reject(result);
                }
            },
            error: function (xhr, status, error) {
                handleAjaxError(xhr);
                reject(error);
            }
        });
    });
};

var postData = function (url, onSuccess = null, onError = null) {
    $.ajax({
        url: url,
        type: 'POST',
        success: function (result) {
            if (result.success) {
                toastr.success(Messages.AlertMessage, result.message);
                if (onSuccess) onSuccess(result);
            } else {
                toastr.error(Messages.AlertMessage, result.message);
                if (onError) onError(result);
            }
        },
        error: function (xhr, status, error) {
            handleAjaxError(xhr);
            if (onError) onError(error);
        }
    });
};


var showValidationErrors = function (form, message) {
    var errorHtml = "<div class='p-3'>" + message + "</div>";
    var closeBtn = `
        <button type="button" class="close-btn btn btn-icon ms-sm-auto position-absolute position-sm-relative m-2 m-sm-0 top-0 end-0 btn btn-icon ms-sm-auto">
            <i class="bi bi-x fs-1 text-danger"></i>
        </button>`;

    form.find(".validation").html(errorHtml + closeBtn).removeClass("d-none").addClass("d-block");

    // Scroll to top ONLY if not inside a modal
    if (form.closest('.modal.show').length === 0) {
        window.scrollTo({ top: 0, behavior: 'smooth' });
    }

    // Close button
    $(".close-btn").off("click").click(function () {
        form.find(".validation").removeClass("d-block").addClass("d-none");
    });
};

var search = function (searchInputSelector, clearBtnSelector, searchBtnSelector, onSearchCallback) {
    const $input = $(searchInputSelector);
    const $clearBtn = $(clearBtnSelector);

    if (!$input.length || !$clearBtn.length) return;

    // إظهار زر المسح عند وجود نص
    $input.on("input", function () {
        if ($(this).val().trim() !== "") {
            $clearBtn.removeClass("d-none");
        } else {
            $clearBtn.addClass("d-none");
        }
    });

    // زر الحذف
    $clearBtn.on("click", function () {
        $input.val("").trigger("input").focus();
    });

    // عند الضغط على زر البحث
    $(searchBtnSelector).off("click").on("click", function () {
        $input.val($input.val().trim());
        onSearchCallback(); // نفذ إعادة تحميل الداتا
    });
};

var deleteFunction = function (url) {
    return new Promise(function (resolve, reject) {
        Swal.fire({
            title: '<span class="fw-bolder fs-5">' + Messages.DeleteConfirmation + '</span>',
            text: Messages.DeleteWarning,
            icon: "error",
            buttonsStyling: false,
            showCancelButton: true,
            confirmButtonText: Messages.Delete,
            cancelButtonText: Messages.Cancel,
            customClass: {
                confirmButton: "btn btn-danger",
                cancelButton: 'btn btn-light'
            },
            preConfirm: (login) => {
                $.ajax({
                    url: url,
                    type: 'DELETE',
                    success: function (result) {
                        if (result.success)
                            toastr.success(Messages.AlertMessage, result.message);
                        else
                            toastr.error(Messages.AlertMessage, result.message);

                        resolve(result);
                    },
                    error: function (xhr, status, error) {
                        handleAjaxError(xhr);
                        reject(error);
                    }
                });
            }
        });
    });
};

/**
 * دالة عامة لرفع الصور إلى الخادم باستخدام AJAX و FormData.
 * 
 * ✅ المزايا:
 * - قابلة لإعادة الاستخدام في أكثر من سيناريو.
 * - تدعم المعاينة المباشرة للصورة (preview) قبل الرفع.
 * - تدعم إرسال Token في ترويسة الطلب (Authorization header).
 * - تستخدم Toastr للتنبيهات بدلاً من رسائل ثابتة.
 * - تدعم BlockUI لمنع التفاعل أثناء الرفع.
 * - التحقق من نوع وحجم الملف قبل الإرسال.

 * 📌 المعاملات (parameters):
 * @param {string} fileInputId - معرف عنصر إدخال الصورة.
 * @param {string} uploadUrl - رابط API لرفع الصورة.
 * @param {string} [folderName] - اسم المجلد المطلوب (اختياري).
 * @param {string} hiddenFieldSelector - المعرف أو المحدد لحقل إدخال الاسم النهائي للصورة.
 * @param {string} [imagePreviewSelector] - معرف أو محدد لعنصر عرض الصورة (اختياري).
 * @param {string} [oldFileNameSelector] - حقل يحتوي على اسم الصورة القديمة ليتم استبدالها (اختياري).
 * @param {string} [token] - Token المصادقة (Authorization Token) إن وُجد.
 * @param {Array} [allowedExtensions] - قائمة بالامتدادات المسموح بها (افتراضي: صور).
 * @param {number} [maxFileSizeKB] - الحد الأعلى لحجم الملف بالكيلوبايت.
 * @param {boolean} [previewImage] - هل يتم عرض الصورة مباشرة؟ (افتراضي: true).
 * @param {string} [blockUISelector] - محدد عنصر BlockUI (افتراضي: ".block_ui").
 * @param {boolean} [showToast] - هل يتم عرض تنبيهات باستخدام Toastr؟ (افتراضي: true).

 * 🧪 أمثلة الاستخدام:

 * 1️⃣ رفع صورة مع العرض المسبق + توكن:
 * uploadImage({
 *   fileInputId: 'BannerImageInput',
 *   uploadUrl: 'https://localhost:7154/api/Banners/UploadBannerImage',
 *   folderName: 'Banners',
 *   hiddenFieldSelector: '#BannerImage',
 *   imagePreviewSelector: '#imgPreview',
 *   token: getCookie("ApiAccessToken")
 * });

 * 2️⃣ رفع صورة بسيطة بدون توكن:
 * uploadImage({
 *   fileInputId: 'UserImage',
 *   uploadUrl: '/Users/UploadProfileImage',
 *   hiddenFieldSelector: '#UserImageName'
 * });
 */
var uploadImage = function ({
    fileInputId,
    target,
    hiddenFieldSelector,
    imagePreviewSelector = '#img',
    oldFileNameSelector = null,
    allowedExtensions = ['jpg', 'jpeg', 'png', 'gif', 'webp'],
    maxFileSizeKB = Messages.acceptFileSize,
    previewImage = true,
    blockUISelector = ".block_ui",
    showToast = true,
    onInvalid = null
}) {
    // حماية ضد المحددات غير النصية
    if (typeof hiddenFieldSelector !== 'string') {
        console.error("uploadImage: One or more selectors are not valid strings.");
        return;
    }

    // BlockUI 
    const blockUIElement = document.querySelector(blockUISelector);
    let blockUI = KTBlockUI.getInstance(blockUIElement);

    if (!blockUI) {
        blockUI = new KTBlockUI(blockUIElement, {
            message: `<div class="blockui-message"><span class="spinner-border text-primary"></span>${Messages.Loading}</div>`,
        });
    }

    let isUploading = false;

    $('#' + fileInputId).off('change').on('change', function () {

        if (isUploading) return;

        const input = document.getElementById(fileInputId);
        const file = input?.files?.[0];
        if (!file) return;

        const fileSizeKB = parseInt(file.size / 1024);
        const extension = file.name.split('.').pop().toLowerCase();

        const isValidExtension = allowedExtensions.includes(extension);

        if (fileSizeKB > maxFileSizeKB || !isValidExtension) {
            const errorMessage = fileSizeKB > maxFileSizeKB
                ? Messages.ImageSizeError
                : Messages.InvalidImageType;

            showValidationErrors($("#form"), errorMessage);
            input.value = '';
            $(hiddenFieldSelector).val('');
            if (imagePreviewSelector) $(imagePreviewSelector).addClass("d-none");
            if (onInvalid) onInvalid();
            return;
        }

        // معاينة الصورة
        if (previewImage && imagePreviewSelector) {
            const reader = new FileReader();
            reader.onload = function (e) {
                $(imagePreviewSelector).attr("src", e.target.result).removeClass("d-none");
            };
            reader.readAsDataURL(file);
        }

        isUploading = true;
        blockUI.block();

        const formData = new FormData();
        formData.append("File", file);
        if (target) formData.append("target", target);
        if (oldFileNameSelector && typeof oldFileNameSelector === 'string') {
            formData.append("oldFileName", $(oldFileNameSelector).val());
        }

        $.ajax({
            url: '/Files/UploadImage',
            type: 'POST',
            data: formData,
            processData: false,
            contentType: false,
            success: function (res) {
                isUploading = false;
                blockUI.release();

                if (res.success === true) {
                    $(hiddenFieldSelector).val(res.relativePath);

                    if (showToast) toastr.success(Messages.AlertMessage, Messages.ImageUploadSuccess);
                } else {
                    if (showToast) toastr.error(Messages.AlertMessage, Messages.ImageUploadFailed);
                }
            },
            error: function (xhr) {
                isUploading = false;
                blockUI.release();
                if (showToast) toastr.error(Messages.AlertMessage, Messages.ImageUploadError);
                handleAjaxError(xhr);
            }
        });
    });
};

/**
 * Starts a Metronic image input made by Views/Shared/_ImageInput.cshtml.
 *   pencil -> the chosen image is uploaded at once and its path is put in the hidden field
 *   cancel -> back to the image the form opened with
 *   remove -> the hidden field is emptied (the server deletes the old file when the form is saved)
 * Call it after the form is on the page (e.g. after a modal is loaded):  initImageInput("userPhoto");
 */
var initImageInput = function (containerId) {
    const container = document.getElementById(containerId);
    if (!container) return;

    const hidden = document.getElementById(containerId + "Path");
    const originalPath = hidden.value;

    // Metronic components on content loaded by AJAX must be started by hand.
    KTImageInput.createInstances();
    container.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(el => new bootstrap.Tooltip(el));
    const imageInput = KTImageInput.getInstance(container);

    uploadImage({
        fileInputId: containerId + "File",
        target: container.dataset.uploadTarget,
        hiddenFieldSelector: "#" + containerId + "Path",
        imagePreviewSelector: null,   // the image input shows the preview itself
        previewImage: false,
        onInvalid: function () { container.querySelector('[data-kt-image-input-action="cancel"]')?.click(); }
    });

    // The pencil says "Choose image" while the picker is empty and "Change image" once it has one.
    const pencil = container.querySelector('[data-kt-image-input-action="change"]');
    const setPencilText = function (hasImage) {
        const text = hasImage ? Messages.ChangeImage : Messages.ChooseImage;
        pencil.setAttribute("data-bs-original-title", text);
        bootstrap.Tooltip.getInstance(pencil)?.setContent({ ".tooltip-inner": text });
    };

    imageInput.on("kt.imageinput.changed", function () { setPencilText(true); });
    imageInput.on("kt.imageinput.canceled", function () { hidden.value = originalPath; setPencilText(!!originalPath); });
    imageInput.on("kt.imageinput.removed", function () { hidden.value = ""; setPencilText(false); });
};

//  upload Attachment
var uploadAttachment = function (fileInput, uploadURL, folderName, hiddenName, hiddenIcon) {
    var flag = true;

    // Create BlockUI instance
    var blockUI = new KTBlockUI(document.querySelector(".block_ui"));

    $('#' + fileInput).off('change').change(function () {
        if (flag == true) {
            flag = false;
            const fileInputElem = document.getElementById(fileInput);
            var my_file = fileInputElem.files[0];

            const size = my_file ? parseInt(my_file.size / 1024) : 0;

            const file = $(this).val();
            const extension = file.substr((file.lastIndexOf('.') + 1)).toLowerCase();

            let icon = "doc.svg";
            if (['jpg', 'jpeg', 'png', 'gif', 'bmp'].includes(extension)) {
                icon = "blank-image.svg";
            } else if (extension === 'pdf') {
                icon = "pdf.svg";
            }

            if (size <= Messages.acceptFileSize) {
                // Block UI before sending the request
                blockUI.block();

                var formData = new FormData();
                formData.append("file", my_file);
                formData.append("folderName", folderName);

                $.ajax({
                    url: uploadURL,
                    type: 'POST',
                    data: formData,
                    cache: false,
                    contentType: false,
                    processData: false,
                    success: function (data) {
                        flag = true;
                        $(".validation").text("");
                        $(".validation").removeClass("d-block").addClass("d-none");

                        $(hiddenName).val(data.fileName);
                        $(hiddenIcon).val(icon);

                        blockUI.release();

                        $("#img").attr("src", "/assets/media/svg/files/" + icon);
                        $("#AttachmentDiv").removeClass("d-none");
                    },
                    error: function () {
                        flag = true;
                        blockUI.release();
                    }
                });
            } else {
                flag = true;
                $(hiddenName).val("");
                $(`#${fileInput}`).val("");
                $("#AttachmentDiv").addClass("d-none");

                const message = size > Messages.acceptFileSize
                    ? Messages.FileSizeError
                    : Messages.SelectFileFaild;

                showValidationErrors($("#form"), message);
            }
        }
    });
}

var general = function () {

    // open myProfile modal
    var myProfileModal = function () {
        $("#myProfileModal").off("click").click(function () {

            $.ajax({
                url: `/Admin/User/MyProfileModal`,
                type: 'GET',
                success: function (result) {
                    $('#modal .modal-content').html(result);
                    $('#modal').modal('show');
                    $('#modal').on('shown.bs.modal', function () {
                        $('input[type="text"]:first', this).focus();
                    });

                    initImageInput("myPhoto");
                    submitMyProfileForm();
                }
            });
        });
    }

    // submit MyProfile Form
    var submitMyProfileForm = function () {
        $("#myProfileForm").on("submit", function (e) {
            e.preventDefault();
            const form = $(this);

            const data = form.serialize();

            saveOrUpdate(`/Admin/User/MyProfile`, data, form)
                .then(function (result) {

                    $.get("/Base/GetUserHeader", function (response) {
                        if (response) {
                            $("#user-header-container").html(response);
                            KTMenu.createInstances(); // init KTMenu
                            general.init();

                            const dashboardName = $("#user-full-name-dashboard");
                            if (dashboardName.length) {
                                const updatedName = $("#user-full-name-header").text();
                                dashboardName.text(updatedName);
                            }

                            if (window.location.pathname.toLowerCase().includes("user")) {
                                const usersTable = $('#Users').DataTable();
                                if (usersTable) {
                                    usersTable.ajax.reload(null, false);
                                    console.log("Reloaded user table from profile update");
                                }
                            }
                        }
                    });

                    $('#modal').modal('hide');
                })
                .catch(function () {
                    return;
                });
        });
    }

    // open  change Password modal
    var changePasswordModal = function () {
        $("#changePasswordModal").off("click").click(function () {

            $.ajax({
                url: `/Admin/User/ChangePasswordModal`,
                type: 'GET',
                success: function (result) {
                    $('#modal .modal-content').html(result);
                    $('#modal').modal('show');
                    $('#modal').on('shown.bs.modal', function () {
                        $('input[type="text"]:first', this).focus();
                    });

                    submitChangePasswordForm();
                }
            });
        });
    }

    // submit Change Password Form
    var submitChangePasswordForm = function () {
        $("#changePasswordForm").on("submit", function (e) {
            e.preventDefault();
            const form = $(this);

            const data = form.serialize();

            saveOrUpdate(`/Admin/User/ChangePassword`, data, form)
                .then(function () {
                    $('#modal').modal('hide');
                })
                .catch(function () {
                    return;
                });
        });
    }

    return {
        init: function () {
            myProfileModal();
            changePasswordModal();

        }
    }
}();

general.init();