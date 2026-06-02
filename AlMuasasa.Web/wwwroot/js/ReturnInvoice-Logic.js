let originalItems = [];
let returnItems = [];
let originalInvoiceId = null;

$(document).ready(function () {
    $('#parentInvoiceNumber').on('keypress', function (e) {
        if (e.which === 13) {
            e.preventDefault();
            fetchOriginalInvoice();
        }
    });

    $('#btnSearchInvoice').on('click', fetchOriginalInvoice);
    $('#btnSaveInvoice').on('click', saveReturnInvoice);
});

async function fetchOriginalInvoice() {
    const invNum = $('#parentInvoiceNumber').val().trim();
    if (!invNum) return;

    try {
        const response = await fetch(`/Invoices/GetInvoiceByNumber?invoiceNumber=${encodeURIComponent(invNum)}`);
        if (!response.ok) throw new Error('فشل الاتصال');

        const data = await response.json();
        console.log('📦 استجابة السيرفر الكاملة:', data);

        if (data.success) {
            originalInvoiceId = data.InvoiceId || data.id || data.invoiceId || data.Id || data.parentInvoiceId || data.ParentInvoiceId;

            if (!originalInvoiceId) {
                Swal.fire('خطأ', 'لم يتم العثور على معرف الفاتورة الأصلية في استجابة السيرفر.', 'error');
                return;
            }

            originalItems = (data.items || data.Items || []).map(item => ({
                productId: item.productId || item.ProductId || item.id,
                productName: item.productName || item.ProductName || item.name,
                quantity: parseFloat(item.quantity || item.Quantity || 0),
                unitPrice: parseFloat(item.unitPrice || item.UnitPrice || 0),
                discountPct: parseFloat(item.discountPct || item.DiscountPct || 0)
            }));

            $('#originalInvoiceInfo').removeClass('d-none');
            $('#searchPlaceholder').addClass('d-none');
            $('#refClientName').text(data.customerName || data.CustomerName || '');
            $('#refInvoiceDate').text(data.date || data.Date || '');

            renderOriginalTable();
        } else {
            Swal.fire('خطأ', data.message || 'الفاتورة غير موجودة أو لا يمكن عمل مرتجع لها', 'error');
        }
    } catch (err) {
        console.error(err);
        Swal.fire('خطأ', 'حدث مشكلة في الاتصال بالسيرفر', 'error');
    }
}

function renderOriginalTable() {
    const $body = $('#originalInvoiceBody');
    $body.empty();

    originalItems.forEach((item, index) => {
        $body.append(`
            <tr class="align-middle">
                <td>
                    <div class="fw-bold">${item.productName}</div>
                    <div class="text-muted" style="font-size: 0.8rem;">
                        سعر الوحدة: ${item.unitPrice} | الخصم: ${item.discountPct}%
                    </div>
                </td>
                <td class="text-center"><span class="badge bg-secondary">${item.quantity}</span></td>
                <td class="text-center">
                    <input type="number" class="form-control form-control-sm return-qty-input text-center mx-auto" 
                           style="width: 80px;" 
                           min="0" max="${item.quantity}" 
                           placeholder="0"
                           onkeypress="handleReturnEnter(event, ${index}, this)">
                </td>
            </tr>
        `);
    });
}

function handleReturnEnter(event, index, input) {
    if (event.which === 13) {
        event.preventDefault();
        const qty = parseFloat(input.value);
        const originalItem = originalItems[index];

        if (isNaN(qty) || qty <= 0) return;

        if (qty > originalItem.quantity) {
            Swal.fire('تنبيه', 'الكمية المدخلة أكبر من الكمية المباعة أساساً!', 'warning');
            return;
        }

        const existingIndex = returnItems.findIndex(i => i.productId === originalItem.productId);
        if (existingIndex > -1) {
            returnItems[existingIndex].quantity = qty;
        } else {
            returnItems.push({
                productId: originalItem.productId,
                productName: originalItem.productName,
                quantity: qty,
                unitPrice: originalItem.unitPrice,
                discountPct: originalItem.discountPct
            });
        }

        renderReturnTable();
        input.value = '';
    }
}

// 1. تحديث دالة رسم الجدول لإضافة زر الحذف بشكل صحيح
function renderReturnTable() {
    const $body = $('#invoiceBody');
    $body.empty();
    let grandTotal = 0;

    returnItems.forEach((item, index) => {
        const lineTotal = item.quantity * item.unitPrice * (1 - item.discountPct / 100);
        grandTotal += lineTotal;

        $body.append(`
            <tr class="item-row align-middle">
                <td>
                    ${item.productName}
                    ${item.discountPct > 0 ? `<br><small class="text-danger">مباع بخصم: ${item.discountPct}%</small>` : ''}
                </td>
                <td class="text-center fw-bold">${item.quantity}</td>
                <td class="text-center text-primary">${lineTotal.toFixed(2)}</td>
                <td class="text-center" style="width:50px;">
                    <button type="button" class="btn btn-sm btn-danger" onclick="removeFromReturn(${index})" title="حذف">
                        <i class="bi bi-x-lg"></i>
                    </button>
                </td>
            </tr>
        `);
    });

    $('#grandTotal').text(grandTotal.toFixed(2));
    $('#btnSaveInvoice').prop('disabled', returnItems.length === 0);
}

// 2. دالة الحذف المباشرة
function removeFromReturn(index) {
    returnItems.splice(index, 1);
    renderReturnTable();
}

// 3. تحديث دالة الحفظ لإظهار رسالة الاختيار وإرسال الحالة
async function saveReturnInvoice() {
    if (returnItems.length === 0 || !originalInvoiceId) {
        Swal.fire('تنبيه', `لا يمكن الحفظ:\n• عدد الأصناف: ${returnItems.length}\n• معرف الفاتورة: ${originalInvoiceId || 'غير محدد'}`, 'warning');
        return;
    }

    const totalAmount = parseFloat($('#grandTotal').text());

    // --- رسالة الاختيار (مسودة أم نهائي) ---
    const { value: chosenStatus } = await Swal.fire({
        title: 'تأكيد حفظ المرتجع',
        text: `إجمالي قيمة المرتجع: ${totalAmount.toFixed(2)} ج.م`,
        icon: 'question',
        showDenyButton: true,
        showCancelButton: true,
        confirmButtonText: 'تأكيد نهائي',
        denyButtonText: 'حفظ مسودة',
        cancelButtonText: 'إلغاء',
        confirmButtonColor: '#dc3545', // لون أحمر مناسب للمرتجعات
        denyButtonColor: '#6c757d',
    });

    // إذا ضغط المستخدم على "إلغاء" أو أغلق النافذة
    if (chosenStatus === undefined) return;

    // تحديد قيمة الـ Status:
    // تأكد أن رقم 2 يعبر عن Finalized ورقم 1 يعبر عن Draft في الـ Enum الخاص بك في #C
    const statusValue = (chosenStatus === true) ? 3 : 1;

    const $btn = $('#btnSaveInvoice');
    $btn.prop('disabled', true).html('<span class="spinner-border spinner-border-sm" role="status"></span> جاري الحفظ...');

    const requestData = {
        parentInvoiceId: originalInvoiceId,
        totalAmount: totalAmount,
        status: statusValue, // ✅ إرسال الحالة هنا بناءً على اختيار المستخدم
        items: returnItems.map(item => ({
            productId: item.productId,
            quantity: item.quantity,
            unitPrice: item.unitPrice,
            discountPct: item.discountPct
        }))
    };

    try {
        const tokenElement = document.querySelector('input[name="__RequestVerificationToken"]');
        const token = tokenElement ? tokenElement.value : '';

        // تأكد أن الـ saveInvoiceUrl معرفة في الـ HTML كالتالي:
        // const saveInvoiceUrl = '@Url.Action("Create", "ReturnInvoices")';
        const apiUrl = typeof saveInvoiceUrl !== 'undefined' ? saveInvoiceUrl : '/ReturnInvoices/Create';

        const response = await fetch(apiUrl, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': token
            },
            body: JSON.stringify(requestData)
        });

        const result = await response.json();

        if (response.ok && result.success) {
            let msg = statusValue === 2 ? 'تم حفظ فاتورة المرتجع النهائية بنجاح' : 'تم حفظ مسودة المرتجع بنجاح';

            Swal.fire('تم بنجاح', msg, 'success').then(() => {
                // توجيه المستخدم لصفحة الطباعة إذا كان الحفظ نهائياً، أو إعادة تحميل الصفحة
                if (statusValue === 2 && result.previewUrl) {
                    window.location.href = result.previewUrl;
                } else {
                    window.location.reload();
                }
            });
        } else {
            Swal.fire('خطأ', result.message || 'حدث خطأ أثناء حفظ الفاتورة', 'error');
            $btn.prop('disabled', false).html('<i class="bi bi-check2-circle me-1"></i> حفظ فاتورة المرتجع');
        }
    } catch (err) {
        console.error('Error saving invoice:', err);
        Swal.fire('خطأ', 'حدث خطأ في الاتصال بالنظام', 'error');
        $btn.prop('disabled', false).html('<i class="bi bi-check2-circle me-1"></i> حفظ فاتورة المرتجع');
    }
}