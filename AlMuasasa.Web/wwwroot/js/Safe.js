
// إدارة الخزنة والورديات - مؤسسة المعرض
// ======================================

let isLoadingBalance = false;
let activeShift = null;

$(document).ready(function () {
    loadBalance();
    loadShiftStatus();
});

function loadBalance() {
    if (isLoadingBalance) return;
    isLoadingBalance = true;

    $.get('/Safe/GetBalance', function (res) {
        if (res.success) {
            $('#balanceDisplay').text(res.balance + ' ج.م');
        } else {
            $('#balanceDisplay').text('خطأ في تحميل الرصيد');
        }
        isLoadingBalance = false;
    }).fail(function () {
        isLoadingBalance = false;
        $('#balanceDisplay').text('خطأ في الاتصال بالسيرفر');
    });
}

function loadShiftStatus() {
    $.get('/SafeShifts/GetActiveShift', function (res) {
        if (res.success && res.shift) {
            activeShift = res.shift;
            var diffClass = res.shift.difference >= 0 ? 'text-success' : 'text-danger';
            var diffSign = res.shift.difference >= 0 ? '+' : '';

            $('#shiftStatusText').html(
                '<strong>الوردية نشطة</strong> | ' +
                'افتتحت: ' + new Date(res.shift.openedAt).toLocaleString('ar-EG') + ' | ' +
                'الرصيد: <strong>' + res.shift.netBalance.toFixed(2) + '</strong> ج.م | ' +
                'الفرق: <span class="' + diffClass + '">' + diffSign + res.shift.difference.toFixed(2) + '</span> ج.م'
            );
            $('#btnOpenShift').hide();
            $('#btnCloseShift').show();
        } else {
            activeShift = null;
            $('#shiftStatusText').html('<span class="text-warning">لا توجد وردية نشطة - اضغط "فتح وردية" للبدء</span>');
            $('#btnOpenShift').show();
            $('#btnCloseShift').hide();
        }
    }).fail(function () {
        $('#shiftStatusText').text('خطأ في تحميل حالة الوردية');
    });
}

function openModal(type) {
    $('#modalTitle').text(type);
    $('#opType').val(type);
    $('#amount').val('');
    $('#safeModal').modal('show');
}

function submitTransaction() {
    var type = $('#opType').val();
    var amount = $('#amount').val();

    if (!amount || parseFloat(amount) <= 0) {
        Swal.fire('خطأ', 'يرجى إدخال مبلغ صحيح', 'error');
        return;
    }

    var url = type === 'إيداع' ? '/Safe/Deposit' : '/Safe/Withdraw';

    $.ajax({
        url: url,
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify({ amount: parseFloat(amount) }),
        success: function (res) {
            $('#safeModal').modal('hide');
            loadBalance();
            loadShiftStatus();
            Swal.fire('نجاح', res.message || 'تمت العملية بنجاح', 'success');
        },
        error: function (err) {
            Swal.fire('خطأ', err.responseJSON ? err.responseJSON.message : 'حدث خطأ', 'error');
        }
    });
}

function openShiftModal() {
    $('#shiftInitialBalance').val('');
    $('#shiftNotes').val('');
    $('#openShiftModal').modal('show');
}

function submitOpenShift() {
    var initialBalance = $('#shiftInitialBalance').val();
    var notes = $('#shiftNotes').val();

    var data = { notes: notes };
    if (initialBalance) {
        data.initialBalance = parseFloat(initialBalance);
    }

    $.ajax({
        url: '/SafeShifts/OpenShift',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify(data),
        success: function (res) {
            $('#openShiftModal').modal('hide');
            loadShiftStatus();
            loadBalance();
            Swal.fire('نجاح', res.message || 'تم فتح الوردية بنجاح', 'success');
        },
        error: function (err) {
            Swal.fire('خطأ', err.responseJSON ? err.responseJSON.message : 'حدث خطأ', 'error');
        }
    });
}

function closeShiftModal() {
    if (!activeShift) return;

    var diffClass = activeShift.difference >= 0 ? 'text-success' : 'text-danger';
    var diffSign = activeShift.difference >= 0 ? '+' : '';

    $('#shiftSummary').html(
        'رصيد البداية: <strong>' + activeShift.initialBalance.toFixed(2) + '</strong> ج.م<br>' +
        'الرصيد الحالي: <strong>' + activeShift.netBalance.toFixed(2) + '</strong> ج.م<br>' +
        'الفرق: <span class="' + diffClass + '">' + diffSign + activeShift.difference.toFixed(2) + '</span> ج.م'
    );
    $('#closeShiftNotes').val('');
    $('#closeShiftModal').modal('show');
}

function submitCloseShift() {
    var notes = $('#closeShiftNotes').val();

    $.ajax({
        url: '/SafeShifts/CloseShift',
        type: 'POST',
        contentType: 'application/json',
        data: JSON.stringify({ notes: notes }),
        success: function (res) {
            $('#closeShiftModal').modal('hide');
            loadBalance();
            loadShiftStatus();
            Swal.fire('نجاح', res.message || 'تم إغلاق الوردية بنجاح', 'success');
        },
        error: function (err) {
            Swal.fire('خطأ', err.responseJSON ? err.responseJSON.message : 'حدث خطأ', 'error');
        }
    });
}
