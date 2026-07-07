/**
 * التبديل الديناميكي بين حقول الأجر اليومي والراتب الشهري داخل المودالات
 * مع دعم حقل الحد الأدنى لأيام الحضور (للشهري فقط)
 */
function toggleWageInputs(selectElement, modalId) {
    const isDaily = selectElement.value === "1";

    const dailyGroup = document.querySelector(`.daily-input-group-${modalId}`);
    const monthlyGroup = document.querySelector(`.monthly-input-group-${modalId}`);
    const minAttendanceGroup = document.querySelector(`.min-attendance-group-${modalId}`);

    if (!dailyGroup || !monthlyGroup) return;

    const dailyInput = dailyGroup.querySelector('input');
    const monthlyInput = monthlyGroup.querySelector('input');
    const minAttendanceInput = minAttendanceGroup ? minAttendanceGroup.querySelector('input') : null;

    if (isDaily) {
        // إظهار حقل اليومية
        dailyGroup.style.display = 'block';
        monthlyGroup.style.display = 'none';
        if (dailyInput) dailyInput.required = true;
        if (monthlyInput) {
            monthlyInput.required = false;
            monthlyInput.value = '';
        }

        // إخفاء حقل الحد الأدنى — غير مطلوب لليومي
        if (minAttendanceGroup) {
            minAttendanceGroup.style.display = 'none';
            if (minAttendanceInput) {
                minAttendanceInput.required = false;
                minAttendanceInput.value = '';
            }
        }
    } else {
        // إظهار حقل الراتب الشهري
        dailyGroup.style.display = 'none';
        monthlyGroup.style.display = 'block';
        if (dailyInput) {
            dailyInput.required = false;
            dailyInput.value = '';
        }
        if (monthlyInput) monthlyInput.required = true;

        // إظهار حقل الحد الأدنى — مطلوب للشهري
        if (minAttendanceGroup) {
            minAttendanceGroup.style.display = 'block';
        }
    }
}

$(document).ready(function () {
    // معالجة submit لكل مودالات الحضور الديناميكية
    $(document).on('submit', '.attendance-ajax-form', function (e) {
        e.preventDefault();
        var $form = $(this);
        var $modal = $form.closest('.modal');

        $.ajax({
            url: $form.attr('action'),
            type: 'POST',
            data: $form.serialize(),
            success: function () {
                $modal.modal('hide');
                location.reload();
            },
            error: function (xhr) {
                var errorMsg = xhr.responseJSON ? xhr.responseJSON.message : "حدث خطأ أثناء الحفظ";
                alert(errorMsg);
            }
        });
    });
});

/**
 * تأكيد حذف الموظف باستخدام SweetAlert2
 */
async function deleteEmployee(id, name) {
    const result = await Swal.fire({
        title: 'هل أنت متأكد؟',
        text: `سيتم حذف الموظف "${name}" نهائياً من قاعدة البيانات!`,
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#ee5253',
        cancelButtonColor: '#6c757d',
        confirmButtonText: 'نعم، احذف',
        cancelButtonText: 'إلغاء',
        customClass: { popup: 'rounded-4' }
    });

    if (result.isConfirmed) {
        const form = document.createElement('form');
        form.method = 'POST';
        form.action = '/Employees/Delete/' + id;
        document.body.appendChild(form);
        form.submit();
    }
}