/**
 * Product-Manage.js
 * ملف موحد لإدارة صفحة إضافة/تعديل المنتج
 *
 * الترتيب المطلوب في الـ View:
 *   1. product-manage.js  (يُعرَّف onCategorySelected أولاً)
 *   2. category-picker.js (يستخدم onCategorySelected)
 */

// ══════════════════════════════════════════════════════════════
// [1] الدالة العالمية — يجب أن تكون في Global Scope تماماً
//     category-picker.js ينادي عليها مباشرة بعد ضغط "تأكيد"
// ══════════════════════════════════════════════════════════════
window.onCategorySelected = function (categoryId, categoryPath) {

    // 1. تحديث الحقل المخفي اللي بيروح للـ Controller
    const idInput = document.getElementById('selectedCategoryId');
    if (idInput) idInput.value = categoryId;

    // 2. تحديث الحقل المخفي للـ Path (اختياري - للعرض فقط)
    const pathInput = document.getElementById('selectedCategoryPath');
    if (pathInput) pathInput.value = categoryPath;

    // 3. تحديث صندوق العرض في الصفحة
    const displayBox = document.getElementById('categoryDisplayBox');
    if (displayBox) {
        displayBox.innerHTML = `
            <i class="bi bi-check-circle-fill text-success me-2"></i>
            <span class="fw-bold text-success">${categoryPath}</span>
            <button type="button"
                    class="btn btn-sm btn-outline-secondary ms-3"
                    onclick="openCategoryPicker()">
                <i class="bi bi-pencil-square me-1"></i>تغيير
            </button>`;
    }

    // 4. إخفاء رسالة الخطأ لو كانت ظاهرة
    const errorEl = document.getElementById('categoryError');
    if (errorEl) errorEl.style.display = 'none';
};


// ══════════════════════════════════════════════════════════════
// [2] دالة فتح المودال — Global عشان الـ HTML يقدر ينادي عليها
// ══════════════════════════════════════════════════════════════
window.openCategoryPicker = function () {
    if (typeof CategoryPicker === 'undefined') {
        console.error('CategoryPicker غير محمل. تأكد من ترتيب الملفات.');
        return;
    }
    // نمرر onCategorySelected مباشرة كـ callback
    CategoryPicker.open(window.onCategorySelected);
};


// ══════════════════════════════════════════════════════════════
// [3] موديول ProductManage — IIFE للوظائف الداخلية
// ══════════════════════════════════════════════════════════════
const ProductManage = (function () {

    let _settings = {
        isEdit: false,
        originalStock: 0
    };

    // ── حساب هامش الربح ───────────────────────────────────────
    function initProfitCalculation() {
        const purchaseInput = document.getElementById('purchasePrice');
        const saleInput = document.getElementById('salePrice');
        const profitAlert = document.getElementById('profitAlert');
        const profitPercent = document.getElementById('profitPercent');
        const profitValue = document.getElementById('profitValue');

        if (!purchaseInput || !saleInput) return;

        function calculate() {
            const purchase = parseFloat(purchaseInput.value) || 0;
            const sale = parseFloat(saleInput.value) || 0;

            if (sale > 0) {
                const profit = sale - purchase;
                const percent = sale > 0 ? ((profit / sale) * 100).toFixed(1) : 0;

                if (profitValue) profitValue.textContent = profit.toFixed(2);
                if (profitPercent) {
                    profitPercent.textContent = `${percent}%`;
                    profitPercent.className = profit >= 0
                        ? 'fw-bold text-success'
                        : 'fw-bold text-danger';
                }
                if (profitAlert) profitAlert.style.display = 'flex';
            } else {
                if (profitAlert) profitAlert.style.display = 'none';
            }
        }

        purchaseInput.addEventListener('input', calculate);
        saleInput.addEventListener('input', calculate);
        calculate(); // تشغيل مباشر عند التحميل (مفيد في Edit)
    }

    // ── تبديل نص حالة النشاط ──────────────────────────────────
    function initStatusToggle() {
        const toggle = document.getElementById('isActiveSwitch');
        const statusText = document.getElementById('statusText');
        const statusIcon = document.getElementById('statusIcon');

        if (!toggle) return;

        function updateStatus(isActive) {
            if (statusText) {
                statusText.textContent = isActive
                    ? 'المنتج نشط ومرئي للعملاء'
                    : 'المنتج غير نشط (مسودة)';
            }
            if (statusIcon) {
                statusIcon.className = isActive
                    ? 'bi bi-toggle-on me-1 text-success'
                    : 'bi bi-toggle-off me-1 text-muted';
            }
        }

        toggle.addEventListener('change', () => updateStatus(toggle.checked));
        updateStatus(toggle.checked); // تحديث أولي
    }

    // ── تحذير تغيير المخزون (Edit فقط) ───────────────────────
    function initStockWarning() {
        if (!_settings.isEdit) return;

        const stockInput = document.getElementById('stockQuantity');
        if (!stockInput) return;

        stockInput.addEventListener('blur', function () {
            const newStock = parseFloat(this.value) || 0;
            const original = _settings.originalStock;

            if (newStock === original) return;

            const diff = newStock - original;
            const action = diff > 0 ? 'إضافة' : 'خصم';
            const absDiff = Math.abs(diff).toFixed(2);

            const confirmed = confirm(
                `⚠️ تنبيه: سيتم ${action} ${absDiff} وحدة من المخزون.\n` +
                `الكمية الحالية: ${original} ← الجديدة: ${newStock}\n\n` +
                `هل تريد المتابعة؟`
            );

            if (!confirmed) {
                this.value = original;
            }
        });
    }

    // ── تنسيق الأرقام عند مغادرة الحقل ──────────────────────
    function initDecimalFormatting() {
        document.querySelectorAll('input[type="number"][step="0.01"]').forEach(input => {
            input.addEventListener('blur', function () {
                if (this.value && !isNaN(this.value)) {
                    this.value = parseFloat(this.value).toFixed(2);
                }
            });
        });
    }

    // ── الدالة العامة للتشغيل ─────────────────────────────────
    function init(config) {
        _settings = Object.assign(_settings, config || {});

        initProfitCalculation();
        initStatusToggle();
        initStockWarning();
        initDecimalFormatting();

        // Focus على حقل الاسم في Create فقط
        if (!_settings.isEdit) {
            const nameInput = document.querySelector('input[name="Name"]');
            if (nameInput) nameInput.focus();
        }
    }

    return { init };

})();