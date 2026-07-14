let invoiceItems = [];
let lastAddedIndex = -1;

// === نظام التحكم في الفوكس بعد إعادة الرسم ===
let pendingFocus = null;   // { index, col: 'qty' | 'discount' }
let mouseNavigating = false; // true لو المستخدم بينتقل بالماوس (mousedown) بين الخلايا

// === متغيرات وضع التعديل (تأتي من الـ Razor) ===
const invoiceId = parseInt('@(Model?.Id ?? 0)');
const invoiceType = '@(ViewBag.InvoiceType as string ?? "Sales")';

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

// 2. التهيئة عند تحميل الصفحة
document.addEventListener('DOMContentLoaded', () => {
    updateDateTime();
    setInterval(updateDateTime, 1000);
    updateItemsCounter();

    if (typeof $.fn.jstree !== "undefined") {
        initTree();
    }

    initResizableColumns();

    // جلب بيانات الفاتورة القديمة لو احنا في وضع التعديل
    if (invoiceId > 0) {
        loadInvoiceDataForEdit(invoiceId);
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

    $(document).on('mousedown', '.qty-input, .discount-input', function () {
        const index = parseInt($(this).data('index'));
        const col = $(this).data('col');
        pendingFocus = { index, col };
        mouseNavigating = true;
    });
});

// 🚀 دالة جلب بيانات الفاتورة وعناصرها للتعديل
async function loadInvoiceDataForEdit(id) {
    // تحديد الـ Endpoint بناءً على نوع الفاتورة (مبيعات أو مشتريات)
    const controllerName = invoiceType === 'Purchase' ? 'PurchaseInvoices' : 'SalesInvoices';
    const url = `/${controllerName}/GetInvoiceDetails?id=${id}`;

    try {
        const response = await fetch(url);
        if (!response.ok) throw new Error('فشل جلب البيانات');

        const data = await response.json();

        if (data) {
            // 1. ملء حقول المورد أو العميل
            $('#clientName').val(invoiceType === 'Purchase' ? data.supplierName : data.customerName);
            $('#clientPhone').val(invoiceType === 'Purchase' ? data.supplierPhone : data.customerPhone);

            // 2. ملء نوع السداد
            $('#paymentType').val(data.paymentType);

            // 3. خريطة العناصر وتحويلها للشكل الي بيفهمه الـ Table بتاعنا
            invoiceItems = data.items.map(item => ({
                id: item.productId,
                name: item.productName,
                price: item.unitPrice,
                discountPct: item.discountPct,
                quantity: item.quantity
            }));

            // 4. إعادة رسم الجدول وتحديث العداد
            renderInvoice();
            updateItemsCounter();
        }
    } catch (err) {
        console.error(err);
        Swal.fire('خطأ', 'فشل في تحميل بيانات الفاتورة الأصلية للتعديل', 'error');
    }
}

// === تغيير عرض الأعمدة بالسحب (Resizable Columns) ===
function initResizableColumns() {
    const container = document.getElementById('invoiceColumnsRow');
    const colCategories = document.getElementById('col-categories');
    const colProducts = document.getElementById('col-products');
    const colInvoice = document.getElementById('col-invoice');
    const handle1 = document.getElementById('resize-handle-1');
    const handle2 = document.getElementById('resize-handle-2');

    if (!container || !colCategories || !colProducts || !colInvoice) return;

    const MIN_PCT = 10;
    const MAX_PCT = 45;
    const MIN_INVOICE_PCT = 30;

    function setupHandle(handle, leftCol, rightCol, adjustRight) {
        if (!handle) return;

        handle.addEventListener('mousedown', function (e) {
            e.preventDefault();

            const containerWidth = container.getBoundingClientRect().width;
            const startX = e.clientX;
            const startLeftWidth = leftCol.getBoundingClientRect().width;
            const startRightWidth = rightCol.getBoundingClientRect().width;
            const categoriesWidthPct = adjustRight
                ? (colCategories.getBoundingClientRect().width / containerWidth) * 100
                : null;

            handle.classList.add('resizing');
            document.body.style.userSelect = 'none';
            document.body.style.cursor = 'col-resize';

            function onMouseMove(ev) {
                const dx = ev.clientX - startX;
                let newLeftWidthPx = startLeftWidth + dx;
                let newLeftPct = (newLeftWidthPx / containerWidth) * 100;

                if (newLeftPct < MIN_PCT || newLeftPct > MAX_PCT) return;

                if (adjustRight) {
                    const remainingForInvoice = 100 - categoriesWidthPct - newLeftPct;
                    if (remainingForInvoice < MIN_INVOICE_PCT) return;

                    leftCol.style.flexBasis = newLeftPct + '%';
                    leftCol.style.maxWidth = newLeftPct + '%';
                } else {
                    let newRightWidthPx = startRightWidth - dx;
                    let newRightPct = (newRightWidthPx / containerWidth) * 100;

                    if (newRightPct < MIN_PCT || newRightPct > MAX_PCT) return;

                    leftCol.style.flexBasis = newLeftPct + '%';
                    leftCol.style.maxWidth = newLeftPct + '%';
                    rightCol.style.flexBasis = newRightPct + '%';
                    rightCol.style.maxWidth = newRightPct + '%';
                }
            }

            function onMouseUp() {
                handle.classList.remove('resizing');
                document.body.style.userSelect = '';
                document.body.style.cursor = '';
                document.removeEventListener('mousemove', onMouseMove);
                document.removeEventListener('mouseup', onMouseUp);
            }

            document.addEventListener('mousemove', onMouseMove);
            document.addEventListener('mouseup', onMouseUp);
        });
    }

    setupHandle(handle1, colCategories, colProducts, false);
    setupHandle(handle2, colProducts, colInvoice, true);
}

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
            themes: { dots: false, icons: true }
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

    pendingFocus = { index: lastAddedIndex, col: 'qty' };
    renderInvoice();
    updateItemsCounter();
}

function updateQty(index, val) {
    invoiceItems[index].quantity = Math.max(0.01, parseFloat(val) || 1);
    if (!mouseNavigating) {
        pendingFocus = { index, col: 'qty' };
    }
    renderInvoice();
}

// تعديل نسبة الخصم
function updateDiscount(index, val) {
    let pct = Math.min(100, Math.max(0, parseFloat(val) || 0));
    invoiceItems[index].discountPct = pct;
    if (!mouseNavigating) {
        pendingFocus = { index, col: 'discount' };
    }
    renderInvoice();
}

function removeItem(index) {
    invoiceItems.splice(index, 1);
    if (lastAddedIndex >= invoiceItems.length) {
        lastAddedIndex = invoiceItems.length - 1;
    }
    pendingFocus = null;
    renderInvoice();
    updateItemsCounter();
}

function handleCellKeydown(event, index, col) {
    if (event.key === 'ArrowDown') {
        event.preventDefault();
        focusCell(index + 1, col);
    } else if (event.key === 'ArrowUp') {
        event.preventDefault();
        focusCell(index - 1, col);
    }
}

function focusCell(index, col) {
    if (index < 0 || index >= invoiceItems.length) return;
    const $el = $(`#${col}-input-${index}`);
    if ($el.length) {
        $el.trigger('focus').select();
    }
}

// 5. رسم الجدول
function renderInvoice() {
    const $body = $('#invoiceBody');
    $body.empty();
    let total = 0;

    invoiceItems.forEach((item, index) => {
        const priceAfterDiscount = item.price * (1 - (item.discountPct / 100));
        const subtotal = priceAfterDiscount * item.quantity;
        total += subtotal;

        $body.append(`
            <tr class="item-row align-middle">
                <td class="small fw-bold">${item.name}</td>
                <td>
                    <input type="number" id="qty-input-${index}"
                           class="form-control form-control-sm text-center qty-input mx-auto" 
                           style="width:60px" value="${item.quantity}" step="0.01" min="0.01"
                           data-index="${index}" data-col="qty"
                           onchange="updateQty(${index}, this.value)"
                           onkeydown="handleCellKeydown(event, ${index}, 'qty')">
                </td>
                <td>
                    <input type="number" id="discount-input-${index}"
                           class="form-control form-control-sm text-center border-warning mx-auto discount-input" 
                           style="width:55px" value="${item.discountPct}"
                           data-index="${index}" data-col="discount"
                           onchange="updateDiscount(${index}, this.value)"
                           onkeydown="handleCellKeydown(event, ${index}, 'discount')">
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

    if (pendingFocus && pendingFocus.index >= 0 && pendingFocus.index < invoiceItems.length) {
        const { index, col } = pendingFocus;
        setTimeout(() => {
            const $target = $(`#${col}-input-${index}`);
            if ($target.length) {
                $target.trigger('focus').select();
            }
        }, 50);
    }
    mouseNavigating = false;
}

// 6. الحفظ (معدلة لتدعم الـ Edit والـ Create سوا)
$('#btnSaveInvoice').on('click', async function () {
    const totalAmount = parseFloat($('#grandTotal').text());
    const paymentType = parseInt($('#paymentType').val());

    const { value: chosenStatus } = await Swal.fire({
        title: invoiceId > 0 ? 'تأكيد تعديل الفاتورة' : 'تأكيد حفظ الفاتورة',
        text: `إجمالي الفاتورة: ${totalAmount} ج.م`,
        icon: 'question',
        showDenyButton: true,
        confirmButtonText: 'تأكيد نهائي',
        denyButtonText: 'حفظ مسودة',
        confirmButtonColor: '#198754',
    });

    if (chosenStatus === undefined) return;
    const statusValue = (chosenStatus === true) ? 3 : 1;

    if (statusValue === 1 && paymentType === 2) {
        Swal.fire({
            title: 'عملية غير صالحة',
            text: 'لا يمكن حفظ الفاتورة كـ "مسودة" إذا كان نوع الدفع "آجل". يرجى تغيير نوع الدفع إلى "نقدي" أو حفظ الفاتورة بشكل نهائي.',
            icon: 'warning',
            confirmButtonText: 'حسناً'
        });
        return;
    }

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

    // 🌟 تحديد مسار الحفظ الديناميكي الذكي
    const defaultController = invoiceType === 'Purchase' ? 'PurchaseInvoices' : 'SalesInvoices';
    const defaultAction = invoiceId > 0 ? 'Edit' : 'Create';
    const apiUrl = window.SAVE_URL || `/${defaultController}/${defaultAction}`;

    // جهزنا الـ Object وبنمرر جواه الـ Id كمان!
    const commandData = {
        id: invoiceId, // لو 0 هيبقي إنشاء جديد، ولو أكبر من 0 السيرفر هيفهم إنه تعديل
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

    if (invoiceType === 'Purchase') {
        commandData.supplierName = $('#clientName').val();
        commandData.supplierPhone = $('#clientPhone').val();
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
            let successText = invoiceId > 0 ? 'تم تعديل الفاتورة بنجاح' : 'تم حفظ الفاتورة بنجاح';
            const currentInvoiceId = result.invoiceId || invoiceId;

            if (paymentType === 2 && statusValue === 3) {
                const remaining = totalAmount - paidAmount;
                successText += `<br>رقم الفاتورة: <strong>${currentInvoiceId}</strong><br>المبلغ المدفوع: <strong>${paidAmount.toFixed(2)} ج.م</strong><br>المتبقي: <strong>${remaining.toFixed(2)} ج.م</strong>`;
            } else {
                successText += `<br>رقم الفاتورة: <strong>${currentInvoiceId}</strong>`;
            }

            const printChoice = await Swal.fire({
                title: 'تمت العملية',
                html: successText,
                icon: 'success',
                showCancelButton: true,
                confirmButtonText: 'طباعة الفاتورة',
                cancelButtonText: 'إغلاق والعودة',
                confirmButtonColor: '#0d6efd',
                cancelButtonColor: '#6c757d'
            });

            if (printChoice.isConfirmed) {
                window.location.href = `/Invoices/Preview/${currentInvoiceId}`;
            } else {
                if (invoiceId > 0) {
                    // لو تعديل، يفضل نرجعه لصفحة لستة الفواتير مثلاً بدال تصفير الشاشة
                    window.location.href = `/${defaultController}/Index`;
                } else {
                    resetInvoice();
                }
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
    pendingFocus = null;
    $('#clientName').val('');
    $('#clientPhone').val('');
    renderInvoice();
    updateItemsCounter();
}