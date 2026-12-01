let originalItems = [];
let returnItems = [];
let originalInvoiceId = null;

// طابق القيم دي مع الـ Enum في الـ C#
const STATUS = { Draft: 1, Finalized: 3 };

const toast = Swal.mixin({
    toast: true,
    position: 'top-end',
    showConfirmButton: false,
    timer: 2000
});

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

            // فاتورة جديدة = نبدأ مرتجع جديد من الصفر
            returnItems = [];
            renderReturnTable();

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
                           data-product-id="${item.productId}"
                           oninput="handleReturnInput(${index}, this)"
                           onkeydown="handleReturnKeydown(event, this)"
                           onwheel="this.blur()">
                </td>
            </tr>
        `);
    });
}

// يتنفذ مع كل رقم بيكتبه المستخدم (بدون Enter)
function handleReturnInput(index, input) {
    const originalItem = originalItems[index];
    let qty = parseFloat(input.value);

    // فاضي أو صفر: نشيل الصنف من المرتجع
    if (isNaN(qty) || qty <= 0) {
        removeReturnItemByProduct(originalItem.productId);
        return;
    }

    // أكبر من المباع: نثبّتها على أقصى كمية مع تنبيه خفيف (بدون ما نقفل الكتابة)
    if (qty > originalItem.quantity) {
        qty = originalItem.quantity;
        input.value = qty;
        toast.fire({ icon: 'warning', title: `أقصى كمية مباعة: ${qty}` });
    }

    const existing = returnItems.find(i => i.productId === originalItem.productId);
    if (existing) {
        existing.quantity = qty;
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
}

// التنقل بالكيبورد بين خانات كمية المرتجع:
// السهم لأسفل / Enter = الصف التالي، السهم لأعلى = الصف السابق
// (ومنع تغيير الرقم بالأسهم)
function handleReturnKeydown(event, input) {
    const key = event.key;
    if (key !== 'Enter' && key !== 'ArrowDown' && key !== 'ArrowUp') return;

    event.preventDefault();
    const $inputs = $('.return-qty-input');
    const current = $inputs.index(input);
    const target = (key === 'ArrowUp') ? current - 1 : current + 1;

    if (target >= 0 && target < $inputs.length) {
        $inputs.eq(target).focus().select();
    }
}

function removeReturnItemByProduct(productId) {
    const idx = returnItems.findIndex(i => i.productId === productId);
    if (idx > -1) {
        returnItems.splice(idx, 1);
        renderReturnTable();
    }
}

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

// الحذف من الجدول الأيسر + تصفير الـ input المقابل في الجدول الأيمن
function removeFromReturn(index) {
    const productId = returnItems[index].productId;
    returnItems.splice(index, 1);
    $(`.return-qty-input[data-product-id="${productId}"]`).val('');
    renderReturnTable();
}

async function saveReturnInvoice() {
    if (returnItems.length === 0 || !originalInvoiceId) {
        Swal.fire('تنبيه', `لا يمكن الحفظ:\n• عدد الأصناف: ${returnItems.length}\n• معرف الفاتورة: ${originalInvoiceId || 'غير محدد'}`, 'warning');
        return;
    }

    const totalAmount = parseFloat($('#grandTotal').text());

    // --- رسالة الاختيار (مسودة أم نهائي) ---
    const result0 = await Swal.fire({
        title: 'تأكيد حفظ المرتجع',
        text: `إجمالي قيمة المرتجع: ${totalAmount.toFixed(2)} ج.م`,
        icon: 'question',
        showDenyButton: true,
        showCancelButton: true,
        confirmButtonText: 'تأكيد نهائي',
        denyButtonText: 'حفظ مسودة',
        cancelButtonText: 'إلغاء',
        confirmButtonColor: '#dc3545',
        denyButtonColor: '#6c757d',
    });

    // إلغاء أو إغلاق النافذة
    if (!result0.isConfirmed && !result0.isDenied) return;

    const statusValue = result0.isConfirmed ? STATUS.Finalized : STATUS.Draft;

    const $btn = $('#btnSaveInvoice');
    $btn.prop('disabled', true).html('<span class="spinner-border spinner-border-sm" role="status"></span> جاري الحفظ...');

    const requestData = {
        parentInvoiceId: originalInvoiceId,
        totalAmount: totalAmount,
        status: statusValue,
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
            const isFinal = statusValue === STATUS.Finalized;
            const msg = isFinal ? 'تم حفظ فاتورة المرتجع النهائية بنجاح' : 'تم حفظ المرتجع بنجاح';

            Swal.fire('تم بنجاح', msg, 'success').then(() => {
                if (isFinal && result.previewUrl) {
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