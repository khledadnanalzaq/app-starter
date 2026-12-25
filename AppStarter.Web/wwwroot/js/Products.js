var products = function () {
    const controller = 'Admin/Product';
    var dt;

    var initDataTable = function () {
        dt = $('#Products').DataTable({
            processing: true,
            serverSide: true,
            autoWidth: false,
            ajax: {
                url: `/${controller}/GetAll`,
                type: "POST",
                datatype: "json",
                data: { "search[value]": serializeArrayToObject("SearchForm") }
            },
            order: [[3, 'asc']],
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
                { data: "name", name: "Name", autowidth: true, render: $.fn.dataTable.render.text() },
                { data: "description", name: "Description", autowidth: true, render: $.fn.dataTable.render.text() },
                { data: "price", name: "Price", autowidth: true, render: $.fn.dataTable.render.text() },
                { data: "stockQuantity", name: "StockQuantity", autowidth: true, render: $.fn.dataTable.render.text() },
                { data: "categoryName", name: "CategoryName", autowidth: true, render: $.fn.dataTable.render.text() },
                {
                    data: "isActive", name: "isActive", width: "10%",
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
                $(row).on('dblclick', function () {
                    getModal("EditModal", data.id, "edit");
                });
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
        $(".btnEdit").off("click").on("click", async function () {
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
                        toastr.error(result.message);
                    }
                    return;
                }

                // الحالة: الرد HTML => عرض المودال
                $('#modal .modal-content').html(result);
                $('#modal').modal('show');
                $('#modal').on('shown.bs.modal', function () {
                    $('input[type="text"]:first', this).focus();
                });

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
                    $('#modal').modal('hide');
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