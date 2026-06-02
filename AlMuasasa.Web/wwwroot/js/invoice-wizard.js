

/**
 * Invoice Wizard Module - 3-Step POS Workflow
 * File: wwwroot/js/invoice-wizard.js
 * 
 * Steps:
 * 1. Basket: Add products with dynamic calculations
 * 2. Details: Customer & invoice header info
 * 3. Preview: Visual review before commit
 */

const InvoiceWizard = (function () {
    'use strict';

    // 🔹 State
    const state = {
        currentStep: 1,
        totalSteps: 3,
        basket: [],  // Array of { productId, name, price, qty, discount }
        customer: {},
        invoice: {},
        config: {}
    };

    // 🔹 Utility: Format currency
    const formatCurrency = (amount) => {
        return parseFloat(amount).toFixed(2) + ' ' + state.config.settings.currency;
    };

    // 🔹 Utility: Calculate line total
    const calculateLineTotal = (item) => {
        const subtotal = item.quantity * item.unitPrice;
        const discount = subtotal * (item.discount / 100);
        return subtotal - discount;
    };

    // 🔹 SweetAlert2 Toast
    const Toast = Swal.mixin({
        toast: true,
        position: 'top-end',
        showConfirmButton: false,
        timer: 3000,
        timerProgressBar: true
    });

    // 🔹 Public API
    const publicAPI = {
        init: function (options) {
            state.config = {
                endpoints: {
                    products: '/Invoices/api/products/search',
                    save: '/Invoices/wizard/save',
                    print: '/Invoices/print'
                },
                settings: {
                    taxRate: 0.15,
                    currency: 'ر.س',
                    storeName: 'معرض الإخوة للأدوات الصحية',
                    storePhone: '920000000'
                },
                initialData: {
                    invoiceDate: ''
                },
                ...options
            };

            console.log('🧾 InvoiceWizard initialized');

            // Initialize steps
            initStep1();
            initStep2();
            initStep3();

            // Bind navigation
            bindNavigation();

            // Set initial data
            if (state.config.initialData.invoiceDate) {
                $('#invoiceDate').val(state.config.initialData.invoiceDate);
            }
        },

        // 🔹 Add item to basket
        addToBasket: function (product) {
            const existing = state.basket.find(i => i.productId === product.id);

            if (existing) {
                existing.quantity++;
                Toast.fire({ icon: 'info', title: `تم زيادة كمية: ${product.name}` });
            } else {
                state.basket.push({
                    productId: product.id,
                    name: product.name,
                    categoryPath: product.categoryPath,
                    unitPrice: parseFloat(product.salePrice),
                    quantity: 1,
                    discount: 0
                });
                Toast.fire({ icon: 'success', title: `✅ أضيف: ${product.name}` });
            }

            renderBasket();
            updateTotals();
            enableNextButton();
        },

        // 🔹 Navigate to next step
        nextStep: function () {
            if (state.currentStep < state.totalSteps) {
                // Validate current step before proceeding
                if (validateStep(state.currentStep)) {
                    goToStep(state.currentStep + 1);
                }
            }
        },

        // 🔹 Navigate to previous step
        prevStep: function () {
            if (state.currentStep > 1) {
                goToStep(state.currentStep - 1);
            }
        },

        // 🔹 Save and print invoice
        confirmAndPrint: async function () {
            if (!validateStep(3)) return;

            try {
                Swal.fire({
                    title: 'جاري الحفظ...',
                    allowOutsideClick: false,
                    didOpen: () => Swal.showLoading()
                });

                const payload = buildSavePayload();

                const response = await fetch(state.config.endpoints.save, {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': getAntiForgeryToken()
                    },
                    body: JSON.stringify(payload)
                });

                const result = await response.json();

                if (result.success) {
                    Swal.fire({
                        icon: 'success',
                        title: 'تم الحفظ!',
                        text: result.message,
                        timer: 2000,
                        showConfirmButton: false
                    });

                    // Open print dialog after short delay
                    setTimeout(() => {
                        window.open(`${state.config.endpoints.print}/${result.invoiceId}?auto=true`, '_blank');
                        // Optional: Reset wizard
                        // resetWizard();
                    }, 2000);
                } else {
                    throw new Error(result.message || 'خطأ غير متوقع');
                }
            } catch (error) {
                console.error('Save error:', error);
                Swal.fire({
                    icon: 'error',
                    title: 'فشل الحفظ',
                    text: error.message
                });
            }
        }
    };

    // 🔹 Private: Step 1 - Basket initialization
    function initStep1() {
        // Product search with debounce
        let searchTimeout;
        $('#productSearch').on('input', function () {
            clearTimeout(searchTimeout);
            const term = $(this).val().trim();

            if (term.length >= 2) {
                searchTimeout = setTimeout(() => {
                    searchProducts(term);
                }, 300);
            } else if (term.length === 0) {
                $('#productResults').html('<div class="text-center text-muted py-4"><small>ابدأ بالبحث لعرض المنتجات</small></div>');
            }
        });

        // Category filter (Select2)
        $('.select2-category').select2({
            theme: 'bootstrap-5',
            placeholder: 'اختر تصنيفاً',
            allowClear: true,
            ajax: {
                url: '/Categories/api/tree',
                dataType: 'json',
                delay: 250,
                processResults: function (data) {
                    return { results: flattenCategories(data) };
                }
            }
        });

        // Basket event delegation
        $('#basketItems').on('click', '.btn-remove', function () {
            const $row = $(this).closest('tr');
            const productId = $row.data('product-id');

            state.basket = state.basket.filter(i => i.productId !== productId);
            $row.fadeOut(200, () => $(this).remove());
            updateTotals();

            if (state.basket.length === 0) {
                $('#basketItems').html(`
                    <tr><td colspan="6" class="text-center text-muted py-4">
                        <i class="bi bi-cart-x fs-4"></i>
                        <p class="mt-2 mb-0">السلة فارغة</p>
                    </td></tr>
                `);
                disableNextButton();
            }
        });

        $('#basketItems').on('change', '.item-qty, .item-discount', function () {
            const $row = $(this).closest('tr');
            const productId = $row.data('product-id');
            const item = state.basket.find(i => i.productId === productId);

            if (item) {
                if ($(this).hasClass('item-qty')) {
                    item.quantity = Math.max(1, parseInt($(this).val()) || 1);
                } else if ($(this).hasClass('item-discount')) {
                    item.discount = Math.min(100, Math.max(0, parseFloat($(this).val()) || 0));
                }

                // Update display
                const total = calculateLineTotal(item);
                $row.find('.item-total').text(formatCurrency(total));
                updateTotals();
            }
        });

        // Clear basket
        $('#btnClearBasket').on('click', async function () {
            const result = await Swal.fire({
                title: 'مسح السلة؟',
                text: 'هل أنت متأكد من إزالة جميع البنود؟',
                icon: 'warning',
                showCancelButton: true,
                confirmButtonText: 'نعم، امسح',
                cancelButtonText: 'إلغاء',
                reverseButtons: true
            });

            if (result.isConfirmed) {
                state.basket = [];
                renderBasket();
                updateTotals();
                disableNextButton();
                Toast.fire({ icon: 'info', title: 'تم مسح السلة' });
            }
        });
    }

    // 🔹 Private: Search products via API
    async function searchProducts(term) {
        try {
            const response = await fetch(`${state.config.endpoints.products}?term=${encodeURIComponent(term)}`);
            const products = await response.json();

            if (products.length === 0) {
                $('#productResults').html('<div class="text-center text-muted py-4"><small>لا توجد نتائج</small></div>');
                return;
            }

            $('#productResults').html(products.map(p => `
                <div class="product-card p-2 mb-2 border rounded hover-shadow" 
                     data-id="${p.id}" 
                     data-name="${escapeHtml(p.name)}"
                     data-price="${p.salePrice}"
                     data-category="${escapeHtml(p.categoryPath || '')}"
                     style="cursor: pointer;">
                    <div class="d-flex justify-content-between align-items-start">
                        <div>
                            <div class="fw-bold small">${escapeHtml(p.name)}</div>
                            ${p.categoryPath ? `<small class="text-muted d-block">${escapeHtml(p.categoryPath)}</small>` : ''}
                        </div>
                        <div class="text-end">
                            <div class="fw-bold text-success">${formatCurrency(p.salePrice)}</div>
                            <small class="text-muted">${p.stockQuantity} متاح</small>
                        </div>
                    </div>
                </div>
            `).join(''));

            // Bind click to add to basket
            $('.product-card').off('click').on('click', function () {
                const product = {
                    id: $(this).data('id'),
                    name: $(this).data('name'),
                    categoryPath: $(this).data('category'),
                    salePrice: $(this).data('price'),
                    stockQuantity: parseInt($(this).find('small').last().text()) || 0
                };
                publicAPI.addToBasket(product);
            });

        } catch (error) {
            console.error('Search error:', error);
            $('#productResults').html('<div class="text-center text-danger py-4"><small>فشل البحث</small></div>');
        }
    }

    // 🔹 Private: Render basket items
    function renderBasket() {
        const $tbody = $('#basketItems');

        if (state.basket.length === 0) {
            $tbody.html(`
                <tr><td colspan="6" class="text-center text-muted py-4">
                    <i class="bi bi-cart-x fs-4"></i>
                    <p class="mt-2 mb-0">السلة فارغة</p>
                </td></tr>
            `);
            return;
        }

        $tbody.html(state.basket.map(item => {
            const total = calculateLineTotal(item);
            return `
                <tr data-product-id="${item.productId}">
                    <td>
                        <strong>${escapeHtml(item.name)}</strong>
                        ${item.categoryPath ? `<br><small class="text-muted">${escapeHtml(item.categoryPath)}</small>` : ''}
                        <input type="hidden" class="item-unit-price" value="${item.unitPrice}">
                    </td>
                    <td><input type="number" class="form-control form-control-sm item-qty" value="${item.quantity}" min="1" data-action="calc"></td>
                    <td>${formatCurrency(item.unitPrice)}</td>
                    <td><input type="number" class="form-control form-control-sm item-discount" value="${item.discount}" min="0" max="100" data-action="calc"></td>
                    <td class="text-end fw-bold item-total">${formatCurrency(total)}</td>
                    <td><button type="button" class="btn btn-sm btn-outline-danger btn-remove"><i class="bi bi-x"></i></button></td>
                </tr>
            `;
        }).join(''));

        $('#itemsCount').text(`${state.basket.length} بنود`);
    }

    // 🔹 Private: Update totals display
    function updateTotals() {
        const subTotal = state.basket.reduce((sum, i) => sum + calculateLineTotal(i), 0);
        const tax = subTotal * state.config.settings.taxRate;
        const grandTotal = subTotal + tax;

        $('#subTotal').text(formatCurrency(subTotal));
        $('#grandTotalPreview').text(formatCurrency(grandTotal));

        // Store for next steps
        state.invoice.subTotal = subTotal;
        state.invoice.taxAmount = tax;
        state.invoice.grandTotal = grandTotal;
    }

    // 🔹 Private: Step 2 initialization
    function initStep2() {
        // Customer phone search
        $('#customerPhone').on('blur', async function () {
            const phone = $(this).val().trim();
            if (phone.length >= 10) {
                try {
                    const response = await fetch(`/Customers/api/search?phone=${encodeURIComponent(phone)}`);
                    const result = await response.json();

                    if (result.found) {
                        $('#customerName').val(result.customer.name);
                        $('#companyName').val(result.customer.companyName || '');
                        Toast.fire({ icon: 'success', title: 'تم العثور على العميل' });
                    }
                } catch (e) {
                    console.log('Customer search error:', e);
                }
            }
        });

        // Payment type change
        $('#paymentType').on('change', function () {
            const $dueDate = $('#dueDateGroup');
            if ($(this).val() === 'مؤجل') {
                $dueDate.slideDown();
                $('#dueDate').prop('required', true);
            } else {
                $dueDate.slideUp();
                $('#dueDate').prop('required', false);
            }
        });
    }

    // 🔹 Private: Step 3 initialization (Preview)
    function initStep3() {
        // Preview is read-only, just render from state
    }

    // 🔹 Private: Navigation logic
    function bindNavigation() {
        $('#btnNext').on('click', () => publicAPI.nextStep());
        $('#btnPrev').on('click', () => publicAPI.prevStep());
        $('#btnConfirm').on('click', () => publicAPI.confirmAndPrint());
    }

    function goToStep(step) {
        // Hide all steps
        $('.wizard-step').addClass('d-none').removeClass('active');
        $(`#step${step}`).removeClass('d-none').addClass('active');

        // Update progress
        state.currentStep = step;
        $('#currentStep').val(step);
        $('#progressBar').css('width', `${(step / state.totalSteps) * 100}%`);

        // Update indicators
        $('.step-indicator').removeClass('active');
        $(`.step-indicator[data-step="${step}"]`).addClass('active');

        // Update buttons
        $('#btnPrev').prop('disabled', step === 1);

        if (step === state.totalSteps) {
            $('#btnNext').addClass('d-none');
            $('#btnConfirm').removeClass('d-none');
            // Render preview
            renderPreview();
        } else {
            $('#btnNext').removeClass('d-none');
            $('#btnConfirm').addClass('d-none');
        }

        // Scroll to top
        window.scrollTo({ top: 0, behavior: 'smooth' });
    }

    function validateStep(step) {
        switch (step) {
            case 1:
                if (state.basket.length === 0) {
                    Swal.fire({
                        icon: 'warning',
                        title: 'السلة فارغة',
                        text: 'أضف منتجاً واحداً على الأقل للمتابعة'
                    });
                    return false;
                }
                return true;

            case 2:
                // Client-side validation handled by HTML5 + jQuery Validation
                return $('#step2Form')[0]?.checkValidity() !== false;

            case 3:
                return true; // Preview is read-only

            default:
                return false;
        }
    }

    function enableNextButton() {
        if (state.currentStep === 1 && state.basket.length > 0) {
            $('#btnNext').prop('disabled', false);
        }
    }

    function disableNextButton() {
        if (state.currentStep === 1) {
            $('#btnNext').prop('disabled', true);
        }
    }

    // 🔹 Private: Render Step 3 Preview
    function renderPreview() {
        // Populate preview fields from state
        $('#previewCustomerName').text($('#customerName').val());
        $('#previewPaymentType').text($('#paymentType').val());

        // Render items preview
        const $items = $('#previewItems');
        $items.html(state.basket.map(item => `
            <tr>
                <td>${escapeHtml(item.name)}</td>
                <td>${item.quantity}</td>
                <td>${formatCurrency(item.unitPrice)}</td>
                <td>${item.discount}%</td>
                <td class="text-end">${formatCurrency(calculateLineTotal(item))}</td>
            </tr>
        `).join(''));

        // Update totals
        $('#previewSubTotal').text(formatCurrency(state.invoice.subTotal));
        $('#previewTax').text(formatCurrency(state.invoice.taxAmount));
        $('#previewGrandTotal').text(formatCurrency(state.invoice.grandTotal));
    }

    // 🔹 Private: Build payload for save
    function buildSavePayload() {
        return {
            customerName: $('#customerName').val(),
            customerPhone: $('#customerPhone').val(),
            companyName: $('#companyName').val(),
            companyPhone: $('#companyPhone').val(),
            invoiceDate: $('#invoiceDate').val(),
            dueDate: $('#paymentType').val() === 'مؤجل' ? $('#dueDate').val() : null,
            paymentType: $('#paymentType').val(),
            notes: $('#notes').val(),
            subTotal: state.invoice.subTotal,
            taxAmount: state.invoice.taxAmount,
            discountAmount: 0,
            items: state.basket.map(i => ({
                productId: i.productId,
                description: i.name,
                quantity: i.quantity,
                unitPrice: i.unitPrice,
                discount: i.discount,
                total: calculateLineTotal(i)
            }))
        };
    }

    // 🔹 Utility: Escape HTML
    function escapeHtml(text) {
        if (!text) return '';
        const map = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#039;' };
        return String(text).replace(/[&<>"']/g, m => map[m]);
    }

    // 🔹 Utility: Get CSRF Token
    function getAntiForgeryToken() {
        return $('input[name="__RequestVerificationToken"]').val() || '';
    }

    // 🔹 Utility: Flatten categories for Select2
    function flattenCategories(nodes, parentPath = '') {
        let results = [];
        nodes.forEach(node => {
            const path = parentPath ? `${parentPath} / ${node.text}` : node.text;
            results.push({
                id: node.id,
                text: `${node.text} ${node.level > 1 ? '(' + path + ')' : ''}`,
                path: path
            });
            if (node.children && node.children.length) {
                results = results.concat(flattenCategories(node.children, path));
            }
        });
        return results;
    }

    return publicAPI;
})();