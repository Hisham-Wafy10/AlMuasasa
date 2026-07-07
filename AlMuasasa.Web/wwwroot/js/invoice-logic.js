let invoiceItems = [];
let lastAddedIndex = -1;

// 1. التحديثات الدورية
function updateDateTime() {
    const now = new Date();
    const options = {
        year: 'numeric', month: '2-digit', day: '2-digit',
        hour: '2-digit', minute: '2-digit', second: '2-digit', hour12: true
    };
    const formatted = now.toLocaleString('ar-EG', options);
    const el = document.getElementById('invoiceDateTime');
    if (el) el.textContent = formatted;
}

function updateItemsCounter() {
    const counterEl = document.getElementById('invoiceItemsCounter');
    if (counterEl) {
        counterEl.textContent = invoiceItems.length;
        counterEl.classList.remove('counter-flash');
        void counterEl.offsetWidth;
        counterEl.classList.add('counter-flash');
    }
}

// 2. التهيئة
document.addEventListener('DOMContentLoaded', () => {
    updateDateTime();
    setInterval(updateDateTime, 1000);
    updateItemsCounter();

    if (typeof $.fn.jstree !== "undefined") {
        initTree();
    }

    $('#productSearch').on('keyup', function () {
        const val = $(this).val().toLowerCase();
        $('.prod-card').filter(function () {
            $(this).toggle($(this).text().toLowerCase().indexOf(val) > -1);
        });
    });

    $(document).on('input', '#swal-paid', function () {
        const total = parseFloat($('#grandTotal').text()) || 0;
        const paid = parseFloat($(this).val()) || 0;
        const remaining = Math.max(0, total - paid);
        $('#swal-remaining').text('المتبقي: ' + remaining.toFixed(2) + ' ج.م');
    });
});

// 3. الشجرة والمنتجات
function initTree() {
    $('#categoryTree').jstree({
        core: {
            data: {
                url: (node) => {
                    const id = node.id === '#' ? null : node.id;
                    return `/Categories/GetCategoryTree${id ? `?parentId=${id}` : ''}`;
                },
                dataType: 'json'
            },
            themes: {
                dots: false,
                icons: true
            }
        }
    });

    $('#categoryTree').on('select_node.jstree', (e, data) => {
        loadProducts(data.node.id);
    });
}

async function loadProducts(catId) {
    const $grid = $('#productsGrid');
    $grid.html('<div class="col-12 text-center py-4"><div class="spinner-border text-primary spinner-border-sm"></div></div>');

    try {
        const res = await fetch(`/Categories/GetCategoryProducts?id=${catId}`);
        const data = await res.json();
        const products = data.products || data || [];

        $grid.empty();
        $('#productCount').text(products.length);

        products.forEach(p => {
            const cleanProduct = { id: p.id || p.Id, name: p.name || p.Name, price: p.price || p.Price || 0 };
            $grid.append(`
                <div class="col">
                    <div class="prod-card" 
                         data-id="${cleanProduct.id}" 
                         data-name="${cleanProduct.name}" 
                         data-price="${cleanProduct.price}"
                         onclick='addToInvoiceFromAttr(this)'>
                        <i class="bi bi-box-seam text-primary fs-4"></i>
                        <div class="fw-bold small mt-1 text-truncate">${cleanProduct.name}</div>
                        <div class="text-success x-small">${cleanProduct.price} ج.م</div>
                    </div>
                </div>
            `);
        });
    } catch (err) {
        $grid.html('<p class="text-danger small">فشل التحميل</p>');
    }
}

function addToInvoiceFromAttr(el) {
    const product = {
        id: el.dataset.id,
        name: el.dataset.name,
        price: parseFloat(el.dataset.price)
    };
    addToInvoice(product);
}

// 4. إدارة العناصر
function addToInvoice(product) {
    const existingIndex = invoiceItems.findIndex(item => item.id === product.id);

    if (existingIndex !== -1) {
        invoiceItems[existingIndex].quantity += 1;
        lastAddedIndex = existingIndex;
    } else {
        invoiceItems.push({
            id: product.id, name: product.name, price: product.price,
            discountPct: 0, quantity: 1
        });
        lastAddedIndex = invoiceItems.length - 1;
    }

    renderInvoice();
    updateItemsCounter();
}

function updateQty(index, val) {
    invoiceItems[index].quantity = Math.max(0.01, parseFloat(val) || 1);
    renderInvoice();
    setTimeout(() => {
        $(`#qty-input-${index}`).focus().select();
    }, 50);
}

function updateDiscount(index, val) {
    let pct = Math.min(100, Math.max(0, parseFloat(val) || 0));
    invoiceItems[index].discountPct = pct;
    renderInvoice();
}

// 🚀 دالة الحذف المباشرة
function removeItem(index) {
    invoiceItems.splice(index, 1);
    if (lastAddedIndex >= invoiceItems.length) {
        lastAddedIndex = invoiceItems.length - 1;
    }
    renderInvoice();
    updateItemsCounter();
}

// 5. رسم الجدول
function renderInvoice() {
    const $body = $('#invoiceBody');
    $body.empty();
    let total = 0;

    invoiceItems.forEach((item, index) => {
        // === التعديل هنا: حساب السعر بعد الخصم أولاً ===
        const priceAfterDiscount = item.price * (1 - (item.discountPct / 100));
        // حساب الإجمالي للسطر بناءً على السعر الجديد
        const subtotal = priceAfterDiscount * item.quantity;

        total += subtotal;

        $body.append(`
            <tr class="item-row align-middle">
                <td class="small fw-bold">${item.name}</td>
                
                <td>
                    <input type="number" id="qty-input-${index}"
                           class="form-control form-control-sm text-center qty-input mx-auto" 
                           style="width:60px" value="${item.quantity}" step="0.01" min="0.01"
                           onchange="updateQty(${index}, this.value)">
                </td>
                
                <td>
                    <input type="number" class="form-control form-control-sm text-center border-warning mx-auto" 
                           style="width:55px" value="${item.discountPct}" onchange="updateDiscount(${index}, this.value)">
                </td>
                
                <td class="small fw-bold text-success text-center" title="السعر الأصلي: ${item.price}">
                    ${priceAfterDiscount.toFixed(2)}
                </td>

                <td class="small fw-bold text-primary text-center">${subtotal.toFixed(2)}</td>
                
                <td class="text-center" style="width:50px">
                    <button type="button" class="btn btn-sm btn-danger" onclick="removeItem(${index})" title="حذف">
                        <i class="bi bi-x-lg"></i>
                    </button>
                </td>
            </tr>
        `);
    });

    $('#grandTotal').text(total.toFixed(2));
    $('#btnSaveInvoice').prop('disabled', invoiceItems.length === 0);

    if (lastAddedIndex >= 0 && lastAddedIndex < invoiceItems.length) {
        setTimeout(() => {
            const $qtyInput = $(`#qty-input-${lastAddedIndex}`);
            if ($qtyInput.length) {
                $qtyInput.focus().select();
            }
        }, 100);
    }
}

// 6. الحفظ
$('#btnSaveInvoice').on('click', async function () {
    const totalAmount = parseFloat($('#grandTotal').text());
    const paymentType = parseInt($('#paymentType').val());

    const { value: chosenStatus } = await Swal.fire({
        title: 'تأكيد الحفظ',
        text: `إجمالي الفاتورة: ${totalAmount} ج.م`,
        icon: 'question',
        showDenyButton: true,
        confirmButtonText: 'تأكيد نهائي',
        denyButtonText: 'حفظ مسودة',
        confirmButtonColor: '#198754',
    });

    if (chosenStatus === undefined) return;

    const statusValue = (chosenStatus === true) ? 3 : 1;

    // === التعديل المطلوب: التحقق من الدفع الآجل مع المسودة ===
    if (statusValue === 1 && paymentType === 2) {
        Swal.fire({
            title: 'عملية غير صالحة',
            text: 'لا يمكن حفظ الفاتورة كـ "مسودة" إذا كان نوع الدفع "آجل". يرجى تغيير نوع الدفع إلى "نقدي" أو حفظ الفاتورة بشكل نهائي.',
            icon: 'warning',
            confirmButtonText: 'حسناً'
        });
        return; // إيقاف العملية وعدم استكمال الحفظ
    }
    // ==========================================================

    let paidAmount = (statusValue === 3) ? totalAmount : 0;

    if (paymentType === 2 && statusValue === 3) {
        const { value: formValues } = await Swal.fire({
            title: 'فاتورة آجلة - تحديد المبلغ المدفوع',
            html:
                '<div style="text-align:right; direction:rtl;">' +
                '<p>إجمالي الفاتورة: <strong>' + totalAmount.toFixed(2) + ' ج.م</strong></p>' +
                '<label for="swal-paid">المبلغ المدفوع الآن:</label>' +
                '<input id="swal-paid" class="swal2-input" type="number" min="0" max="' + totalAmount + '" step="0.01" placeholder="0.00">' +
                '<p id="swal-remaining" style="margin-top:10px; color:#6c757d;">المتبقي: ' + totalAmount.toFixed(2) + ' ج.م</p>' +
                '</div>',
            focusConfirm: false,
            showCancelButton: true,
            confirmButtonText: 'تأكيد وحفظ',
            cancelButtonText: 'إلغاء',
            confirmButtonColor: '#198754',
            preConfirm: () => {
                const paid = parseFloat(document.getElementById('swal-paid').value);
                if (isNaN(paid) || paid < 0) {
                    Swal.showValidationMessage('يرجى إدخال مبلغ صحيح');
                    return false;
                }
                if (paid > totalAmount) {
                    Swal.showValidationMessage('المبلغ المدفوع لا يمكن أن يتجاوز إجمالي الفاتورة');
                    return false;
                }
                return paid;
            }
        });

        if (formValues === undefined) return;
        paidAmount = formValues;
    }

    const apiUrl = window.SAVE_URL || '/SalesInvoices/Create';

    const commandData = {
        status: statusValue,
        paymentType: paymentType,
        paidAmount: paidAmount,
        items: invoiceItems.map(item => ({
            productId: item.id,
            productName: item.name,
            quantity: item.quantity,
            unitPrice: item.price,
            discountPct: item.discountPct
        }))
    };

    if (window.PAGE_TYPE === 'Purchase') {
        commandData.supplierName = $('#supplierName').val() || $('#clientName').val();
        commandData.supplierPhone = $('#supplierPhone').val() || $('#clientPhone').val();
    } else {
        commandData.customerName = $('#clientName').val();
        commandData.customerPhone = $('#clientPhone').val();
    }

    try {
        const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
        const response = await fetch(apiUrl, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': token
            },
            body: JSON.stringify(commandData)
        });

        const result = await response.json();
        if (result.success) {
            let successText = 'تم حفظ الفاتورة بنجاح';
            if (paymentType === 2 && statusValue === 3) {
                const remaining = totalAmount - paidAmount;
                successText = `تم حفظ الفاتورة الآجلة<br>رقم الفاتورة: <strong>${result.invoiceId}</strong><br>المبلغ المدفوع: <strong>${paidAmount.toFixed(2)} ج.م</strong><br>المتبقي على العميل: <strong>${remaining.toFixed(2)} ج.م</strong>`;
            } else {
                successText += `<br>رقم الفاتورة: <strong>${result.invoiceId}</strong>`;
            }

            const printChoice = await Swal.fire({
                title: 'تم الحفظ',
                html: successText,
                icon: 'success',
                showCancelButton: true,
                confirmButtonText: 'طباعة الفاتورة',
                cancelButtonText: 'إغلاق والعودة',
                confirmButtonColor: '#0d6efd',
                cancelButtonColor: '#6c757d'
            });

            if (printChoice.isConfirmed) {
                window.location.href = `/Invoices/Preview/${result.invoiceId}`;
            } else {
                resetInvoice();
            }
        } else {
            Swal.fire('خطأ', result.message || 'فشل الحفظ', 'error');
        }
    } catch (err) {
        Swal.fire('خطأ', 'تعذر الاتصال بالسيرفر', 'error');
    }
});

function resetInvoice() {
    invoiceItems = [];
    lastAddedIndex = -1;
    $('#clientName').val('');
    $('#clientPhone').val('');
    renderInvoice();
    updateItemsCounter();
}