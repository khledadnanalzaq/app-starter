var users = function () {
    const controller = 'Admin/User';
    var dt;

    var initDataTable = function () {
        dt = $('#Users').DataTable({
            processing: true,
            serverSide: true,
            autoWidth: false,
            ajax: {
                url: `/${controller}/GetAll`,
                type: "POST",
                datatype: "json",
                data: { "search[value]": serializeArrayToObject("SearchForm") }
            },
            order: [[2, 'asc']],
            columnDefs: [{
                targets: [0],
                visible: true,
                searchable: false
            }],
            columns: [
                {
                    width: "5%",
                    render: function (data, type, row, meta) {
                        return meta.settings._iDisplayStart + meta.row + 1;
                    },
                    orderable: false
                },
                {
                    width: "7%",
                    render: function (data, type, row) {
                        // Same default as DefaultImages.UserAvatar (C#) for users without a photo.
                        var imgPath = "/assets/media/svg/avatars/blank.svg";

                        if (row.profilePhotoPath && row.profilePhotoPath !== "") {
                            imgPath = row.profilePhotoPath;
                        }

                        return `<img class="image-input image-input-circle" width="40" src="${imgPath}" />`;
                    },
                    orderable: false
                },
                { data: "fullName", name: "FullName", autowidth: true, render: $.fn.dataTable.render.text() },
                { data: "userName", name: "UserName", autowidth: true, render: $.fn.dataTable.render.text() },
                { data: "roleName", name: "Role.Name", orderable: false, autowidth: true, render: $.fn.dataTable.render.text() },
                {
                    data: "gender",
                    name: "Gender",
                    autoWidth: true,
                    render: function (data, type, row) {
                        if (data === 0 || data === "Male") return Messages.Male;
                        if (data === 1 || data === "Female") return Messages.Female;
                        return "";
                    }
                },
                {
                    data: "isActive", name: "isActive",
                    autowidth: true,
                    width: "10%",
                    render: function (data, type, row) {
                        if (row.isActive) {
                            return `<span class="badge badge-light-success fs-6">${Messages.Active}</span>`;
                        } else {
                            return `<span class="badge badge-light-danger fs-6">${Messages.Inactive}</span>`;
                        }
                    }
                },
                { data: "actions", orderable: false, searchable: false, width: "6%" }
            ],
            rowCallback: function (row, data, index) {
            },
            language: Language
        });

        dt.on('draw', function () {
            KTMenu.createInstances(); // init KTMenu

            deleteElement();
            openEditModal();
            toggleActivation();
        });
    }

    // search funcation
    var searchForm = function () {
        search("#searchInput", "#clearSearchBtn", ".btnSearch", function () {
            dt.destroy();
            initDataTable();
        });
    };

    // open create model
    var openCreateModal = function () {
        $(".openModal").off("click").on("click", function () {
            getModal("CreateModal", 0, "create");
        });
    };

    // open Edit model
    var openEditModal = function () {
        $(".btnEdit").off("click").on("click", function () {
            const elementId = $(this).attr("element-id");
            getModal("EditModal", elementId, "edit");
        });
    };

    var getModal = function (action, elementId, mode) {
        $.ajax({
            url: `/${controller}/${action}/${elementId}`,
            type: 'GET',
            success: function (result, status, xhr) {
                var contentType = xhr.getResponseHeader("content-type") || "";

                if (contentType.indexOf("application/json") > -1) {
                    // الحالة: الرد JSON => رسالة خطأ
                    if (!result.success) {
                        toastr.error(Messages.AlertMessage, result.message);
                    }
                    return;
                }

                // الحالة: الرد HTML => عرض المودال
                $('#modal-lg .modal-content').html(result);
                $('#modal-lg').modal('show');
                $('#modal-lg').on('shown.bs.modal', function () {
                    $('input[type="text"]:first', this).focus();
                });

                KTApp.init(); // init KTApp including Select2
                initImageInput("userPhoto");
                submitForm(mode);
            },
            error: function () {
                toastr.error(Messages.AlertMessage, Messages.OperationFailed);
            }
        });
    };

    // submit funcation
    var submitForm = function (mode) {
        $("#form").on("submit", function (e) {
            e.preventDefault();
            const form = $(this);
            const data = form.serialize();

            let url = mode === "edit"
                ? `/${controller}/Edit/`
                : `/${controller}/Create/`;

            saveOrUpdate(url, data, form)
                .then(function (result) {
                    if (result.isNameChanged) {
                        $("#userName").text(result.newName);
                    }

                    if (result.isAvatarChanged) {
                        $(".userAvatarUrl").attr("src", `/Images/${result.newAvatar}`);
                    }

                    $('#modal-lg').modal('hide');
                    dt.ajax.reload(null, false);
                })
                .catch(function () {
                    return;
                });
        });
    };

    // delete function
    var deleteElement = function () {
        $(".btnDelete").off("click").click(function () {
            const elementId = $(this).attr("element-id");

            deleteFunction(`/${controller}/Delete/${elementId}`)
                .then(function (result) {
                    if (result && result.success) {
                        dt.ajax.reload(null, false);
                    }
                });
        });
    };

    // Toggle Activation
    var toggleActivation = function () {
        $(".btnToggleActivation").off("click").on("click", function () {
            const id = $(this).attr("element-id");
            postData(`/${controller}/ToggleActivation/${id}`, function () {
                dt.ajax.reload(null, false);
            });
        });
    }

    return {
        init: function () {
            initDataTable();
            searchForm();
            openCreateModal();
        }
    }
}();