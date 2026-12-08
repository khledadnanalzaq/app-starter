var userPermissions = function () {
    const controller = 'Admin/UserPermissions';

    function showPermissionLoading() {
        $('#permission-loading-overlay').css('display', 'flex'); // show with flex center
    }

    function hidePermissionLoading() {
        $('#permission-loading-overlay').hide();
    }

    // No role chosen: every checkbox is empty and locked and Save is off.
    // A role chosen: the checkboxes show that role's permissions (unlocked for users who may edit).
    function setRoleChosen(chosen) {
        const canEdit = $('#permission-tree-container').data('can-edit') === true;

        if (!chosen) {
            $('input.child-permission').prop('checked', false);
            $('input.parent-permission').prop('checked', false).prop('indeterminate', false);
        }

        $('input.child-permission, input.parent-permission').prop('disabled', !(chosen && canEdit));
        $('.btnSubmit').prop('disabled', !(chosen && canEdit));
    }

    var initCheckboxes = function () {
        setRoleChosen(!!$('#userTypeSelect').val());


        // Initialize parent checkbox based on children
        $('.permission-group').each(function () {
            const parentCheckbox = $(this).find('.parent-permission');
            const childCheckboxes = $(this).find('.child-permission');

            const allChecked = childCheckboxes.length > 0 &&
                childCheckboxes.filter(':checked').length === childCheckboxes.length;

            if (allChecked) {
                parentCheckbox.prop('checked', true).trigger('change');
            } else {
                parentCheckbox.prop('checked', false);
                parentCheckbox.prop('indeterminate', childCheckboxes.filter(':checked').length > 0);
            }
        });

        // Parent checkbox toggles all children
        $('.parent-permission').on('change', function () {
            const group = $(this).closest('.permission-group');
            const checked = $(this).prop('checked');
            group.find('.child-permission').prop('checked', checked);
            $(this).prop('indeterminate', false); // remove indeterminate if manually changed
        });

        // Child checkbox updates parent state
        $('.child-permission').on('change', function () {
            const group = $(this).closest('.permission-group');
            const parentCheckbox = group.find('.parent-permission');
            const childCheckboxes = group.find('.child-permission');

            const allChecked = childCheckboxes.length === childCheckboxes.filter(':checked').length;
            const anyChecked = childCheckboxes.filter(':checked').length > 0;

            parentCheckbox.prop('checked', allChecked);
            parentCheckbox.prop('indeterminate', !allChecked && anyChecked);
        });


        // Save handler
        $('.btnSubmit').on('click', function (e) {
            e.preventDefault();

            let selectedRoleId = $('#userTypeSelect').val();

            if (!selectedRoleId) {
                toastr.warning(Messages.SelectRoleFirst);
                return;
            }

            showPermissionLoading();

            let formData = $('#permissionsForm').serialize(); // gets permissions[]

            let $btn = $(this);

            $btn.prop('disabled', true);

            $.ajax({
                url: `/${controller}/SaveRolePermissions`,
                method: 'POST',
                data: formData + '&roleId=' + selectedRoleId,  // include role
                success: function () {
                    toastr.success(Messages.PermissionsUpdated);
                },
                error: function () {
                    toastr.error(Messages.PermissionsUpdateFailed);
                },
                complete: function () {
                    $btn.prop('disabled', false);
                    hidePermissionLoading();
                }
            });
        });

        // Role select change handler
        $('#userTypeSelect').on('change', function () {

            let roleId = $(this).val();

            setRoleChosen(!!roleId);

            if (!roleId) return;

            showPermissionLoading();

            $.ajax({
                url: `/${controller}/GetPermissionsByRoleId`,
                type: 'GET',
                data: { roleId: roleId },
                success: function (permissions) {
                    // Uncheck all
                    $('input.child-permission').prop('checked', false);
                    $('input.parent-permission').prop('checked', false).prop('indeterminate', false);

                    // Re-check according to new list
                    permissions.forEach(function (perm) {
                        let checkbox = $('input.child-permission[value="' + perm + '"]');
                        checkbox.prop('checked', true).trigger('change');
                    });
                },
                error: function () {
                    toastr.error(Messages.AlertMessage, Messages.PermissionsLoadFailed);
                },
                complete: function () {
                    hidePermissionLoading();
                }
            });
        });
    }


    return {
        init: function () {
            initCheckboxes();
        }
    }
}();