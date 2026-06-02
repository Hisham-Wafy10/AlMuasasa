let invoiceItems = [];
let lastAddedIndex = -1;

// 1. جلب بيانات الفاتورة عند فتح الصفحة
async function loadInvoiceForEdit(id) {
    try {
        const response = await fetch(`${getInvoiceForEditUrl}?id=${id}`);
        if (!response.ok) throw new Error('فشل الاتصال بالسيرفر');
        const data = await response.json();

        if (!data.success) {
            Swal.fire('خطأ', data.message || 'الفاتورة غير موجودة أو لا يمكن تعديلها', 'error');
            return;
        }

        window.currentInvoiceType = data.invoiceType || window.currentInvoiceType;

        if (window.currentInvoiceType === 'Purchase') {
            $('#clientName').val(data.supplierName || '');
            $('#clientPhone').val(data.supplierPhone || '');
        } else {
            $('#clientName').val(data.customerName || '');
            $('#clientPhone').val(data.customerPhone || '');
        }

        const pType = data.paymentType?.toString() || '1';
        if ($('#paymentType').length) $('#paymentType').val(pType);
        if ($('#paymentTypeHidden').length) $('#paymentTypeHidden').val(pType);

        $('#invoiceDateTime').text(data.invoiceDate || new Date().toLocaleString('ar-EG'));

        invoiceItems = (data.items || []).map(item => ({
            id: item.productId,
            name: item.productName,
            price: parseFloat(item.unitPrice),
            quantity: parseFloat(item.quantity),
            discountPct: parseFloat(item.discountPct || 0)
        }));

        renderInvoice();
        updateItemsCounter();
        $('#btnSaveInvoice').prop('disabled', invoiceItems.length === 0);
    } catch (err) {
        console.error(err);
        Swal.fire('خطأ', 'حدث خطأ أثناء تحميل بيانات الفاتورة', 'error');
    }
}

// 2. التهيئة
document.addEventListener('DOMContentLoaded', () => {
    updateDateTime();
    setInterval(updateDateTime, 1000);
    updateItemsCounter();
    if (typeof $.fn.jstree !== "undefined") initTree();
    $('#productSearch').on('keyup', function () {
        const val = $(this).val().toLowerCase();
        $('.prod-card').filter(function () { $(this).toggle($(this).text().toLowerCase().indexOf(val) > -1); });
    });
    if (editInvoiceId) loadInvoiceForEdit(editInvoiceId);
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
            themes: { dots: false, icons: true, name: "default", responsive: true }
        }
    });
    $('#categoryTree').on('select_node.jstree', (e, data) => loadProducts(data.node.id));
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
            const clean = { id: p.id || p.Id, name: p.name || p.Name, price: p.price || p.Price || 0 };
            $grid.append(`
                <div class="col">
                    <div class="prod-card" data-id="${clean.id}" data-name="${clean.name}" data-price="${clean.price}" onclick='addToInvoiceFromAttr(this)'>
                        <i class="bi bi-box-seam text-primary fs-4"></i>
                        <div class="fw-bold small mt-1 text-truncate">${clean.name}</div>
                        <div class="text-success x-small">${clean.price} ج.م</div>
                    </div>
                </div>`);
        });
    } catch { $grid.html('<p class="text-danger small">فشل التحميل</p>'); }
}

function addToInvoiceFromAttr(el) {
    addToInvoice({ id: el.dataset.id, name: el.dataset.name, price: parseFloat(el.dataset.price) });
}

// 4. إدارة الأصناف
function addToInvoice(product) {
    const idx = invoiceItems.findIndex(i => i.id === product.id);
    if (idx !== -1) { invoiceItems[idx].quantity += 1; lastAddedIndex = idx; }
    else { invoiceItems.push({ ...product, discountPct: 0, quantity: 1 }); lastAddedIndex = invoiceItems.length - 1; }
    renderInvoice(); updateItemsCounter();
}

function updateQty(index, val) {
    invoiceItems[index].quantity = Math.max(1, parseInt(val) || 1);
    renderInvoice();
    setTimeout(() => $(`#qty-input-${index}`).focus().select(), 50);
}

function updateDiscount(index, val) {
    invoiceItems[index].discountPct = Math.min(100, Math.max(0, parseFloat(val) || 0));
    renderInvoice();
}

function removeItem(index) {
    invoiceItems.splice(index, 1);
    if (lastAddedIndex >= invoiceItems.length) lastAddedIndex = invoiceItems.length - 1;
    renderInvoice(); updateItemsCounter();
}

// 5. الرسم والحسابات
function renderInvoice() {
    const $body = $('#invoiceBody'); $body.empty(); let total = 0;
    invoiceItems.forEach((item, index) => {
        const sub = item.price * item.quantity * (1 - item.discountPct / 100);
        total += sub;
        $body.append(`
            <tr class="item-row align-middle">
                <td class="small fw-bold">${item.name}</td>
                <td><input type="number" id="qty-input-${index}" class="form-control form-control-sm text-center qty-input mx-auto" style="width:60px" value="${item.quantity}" onchange="updateQty(${index}, this.value)"></td>
                <td><input type="number" class="form-control form-control-sm text-center border-warning mx-auto" style="width:55px" value="${item.discountPct}" onchange="updateDiscount(${index}, this.value)"></td>
                <td class="small fw-bold text-primary text-center">${sub.toFixed(2)}</td>
                <td class="text-center"><i class="bi bi-x-circle-fill delete-btn fs-5" onclick="removeItem(${index})" title="حذف البند"></i></td>
            </tr>`);
    });
    $('#grandTotal').text(total.toFixed(2));
    $('#btnSaveInvoice').prop('disabled', invoiceItems.length === 0);
    if (lastAddedIndex >= 0 && lastAddedIndex < invoiceItems.length) {
        setTimeout(() => { const $q = $(`#qty-input-${lastAddedIndex}`); if ($q.length) $q.focus().select(); }, 100);
    }
}

function updateDateTime() {
    const now = new Date();
    const el = document.getElementById('invoiceDateTime');
    if (el) el.textContent = now.toLocaleString('ar-EG', { year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', second: '2-digit', hour12: true });
}

function updateItemsCounter() {
    const el = document.getElementById('invoiceItemsCounter');
    if (el) { el.textContent = invoiceItems.length; el.classList.remove('counter-flash'); void el.offsetWidth; el.classList.add('counter-flash'); }
}

// 6. زر التحديث (ديناميكي حسب النوع)
$('#btnSaveInvoice').on('click', async function () {
    const totalAmount = parseFloat($('#grandTotal').text());
    const isPurchase = window.currentInvoiceType === 'Purchase';
    const paymentType = isPurchase ? 1 : parseInt($('#paymentType').val());

    const updateChoice = await Swal.fire({
        title: 'خيارات التحديث',
        text: `الإجمالي الحالي: ${totalAmount.toLocaleString('ar-EG')} ج.م`,
        icon: 'question',
        showDenyButton: true,
        showCancelButton: true,
        confirmButtonText: 'تحديث وتحويل لنهائي',
        denyButtonText: 'تحديث فقط (مسودة)',
        cancelButtonText: 'إلغاء',
        confirmButtonColor: '#198754',
        denyButtonColor: '#0d6efd'
    });

    if (updateChoice.isDismissed) return;
    const shouldFinalize = updateChoice.isConfirmed;

    let paidAmount = totalAmount;
    if (shouldFinalize && paymentType === 2) {
        const { value: inputAmount, isConfirmed } = await Swal.fire({
            title: 'دفع جزئي (آجل)',
            html: `إجمالي الفاتورة: <b>${totalAmount.toLocaleString('ar-EG')}</b> ج.م<br>أدخل المبلغ المدفوع حالياً:`,
            input: 'number',
            inputValue: 0,
            inputAttributes: { min: 0, max: totalAmount, step: 0.01 },
            showCancelButton: true,
            confirmButtonText: 'تأكيد',
            cancelButtonText: 'إلغاء',
            confirmButtonColor: '#198754'
        });
        if (!isConfirmed) return;
        paidAmount = parseFloat(inputAmount) || 0;
    }

    const baseItems = invoiceItems.map(i => ({
        productId: i.id, productName: i.name, quantity: i.quantity, unitPrice: i.price, discountPct: i.discountPct
    }));

    let commandData = {
        invoiceId: editInvoiceId,
        shouldFinalize: shouldFinalize,
        paidAmount: paidAmount,
        items: baseItems
    };

    if (window.currentInvoiceType === 'Sales') {
        commandData.customerName = $('#clientName').val()?.trim() || null;
        commandData.customerPhone = $('#clientPhone').val()?.trim() || null;
        commandData.paymentType = paymentType;
    } else if (window.currentInvoiceType === 'Purchase') {
        commandData.supplierName = $('#clientName').val()?.trim() || null;
        commandData.supplierPhone = $('#clientPhone').val()?.trim() || null;
        commandData.paymentType = 1;
    }

    try {
        const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
        const response = await fetch(`${saveInvoiceUrl}/${editInvoiceId}`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
            body: JSON.stringify(commandData)
        });

        if (!response.ok) {
            const errText = await response.text();
            console.error('Server Error:', errText);
            throw new Error(`HTTP ${response.status}`);
        }

        const result = await response.json();
        if (!result.success) {
            Swal.fire('خطأ', result.message || 'فشل تحديث الفاتورة', 'error');
            return;
        }

        const printChoice = await Swal.fire({
            title: shouldFinalize ? 'تم التحديث والتحويل بنجاح' : 'تم التحديث بنجاح',
            text: 'هل تريد الطباعة الآن؟',
            icon: 'success',
            showCancelButton: true,
            confirmButtonText: 'طباعة',
            cancelButtonText: 'إغلاق والعودة',
            confirmButtonColor: '#0d6efd'
        });

        if (printChoice.isConfirmed) {
            window.location.href = `${previewInvoiceUrl}/${editInvoiceId}`;
        } else {
            window.location.href = indexUrl;
        }

    } catch (err) {
        console.error(err);
        Swal.fire('خطأ', 'فشل الاتصال بالسيرفر أو حدث خطأ غير متوقع', 'error');
    }
});