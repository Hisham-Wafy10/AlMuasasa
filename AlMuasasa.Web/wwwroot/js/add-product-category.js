// ==========================================
// Category & Product Management Logic
// ==========================================

// Global State
let ctxNodeId = null;
let ctxNodeText = null;
let currentCategoryId = null;

const antiForgery = () => $('input[name="__RequestVerificationToken"]').val();

document.addEventListener('DOMContentLoaded', () => {
    initTree();
    initCascadingDropdowns();
});

//// JSTREE INIT
//function initTree() {
//    $('#categoryTree').jstree({
//        core: {
//            data: {
//                url: (node) => {
//                    const id = node.id === '#' ? null : node.id;
//                    return `/Categories/GetCategoryTree${id ? `?parentId=${id}` : ''}`;
//                },
//                dataType: 'json',
//                cache: false
//            },
//            themes: { name: 'default', responsive: true, dots: true },
//            check_callback: false
//        },
//        plugins: ['wholerow']
//    });

//    $('#categoryTree').on('select_node.jstree', function (e, data) {
//        const node = data.node;
//        currentCategoryId = node.id; // تخزين الـ ID الحالي
//        loadProducts(node.id, node.text); // استدعاء فانكشن التحميل
//    });

//    //$('#categoryTree').on('contextmenu.jstree', function (e) {
//    //    e.preventDefault();

//    //    const tree = $.jstree.reference(this);

//    //    const node = tree.get_node(e.target);

//    //    if (!node || node.id === "#") return;

//    //    ctxNodeId = node.id;
//    //    ctxNodeText = node.text;

//    //    const level = (node.data && node.data.level) ? node.data.level : 1;

//    //    $('#ctxMenu .menu-item:first').toggle(level < 3);

//    //    showContextMenu(e.clientX, e.clientY);
//    //});



//    // Right Click Context Menu


//    $('#categoryTree').on('contextmenu.jstree', function (e, data) {
//        e.preventDefault();
//        const node = $.jstree.reference(this).get_node(data.node || e.target);
//        if (!node) return;

//        ctxNodeId = node.id;
//        ctxNodeText = node.text;

//        const level = node.data ? node.data.level : 1;
//        $('#ctxMenu .menu-item:first').toggle(level < 3);

//        showContextMenu(e.clientX, e.clientY);
//    });

//    $(document).on('click', () => hideContextMenu());
//}

// CONTEXT MENU


function initTree() {
    $('#categoryTree').jstree({
        core: {
            data: {
                url: (node) => {
                    const id = node.id === '#' ? null : node.id;
                    return `/Categories/GetCategoryTree${id ? `?parentId=${id}` : ''}`;
                },
                dataType: 'json',
                cache: false
            },
            themes: { name: 'default', responsive: true, dots: true },
            check_callback: false
        },
        plugins: ['wholerow']
    });

    // 1. الجزء المسؤول عن تحميل المنتجات لما تضغط كليك شمال
    $('#categoryTree').on('select_node.jstree', function (e, data) {
        const node = data.node;
        currentCategoryId = node.id; // تخزين الـ ID الحالي
        loadProducts(node.id, node.text); // استدعاء فانكشن التحميل
    });

    // 2. الجزء المسؤول عن المنيو (Right Click) - نسخة واحدة سليمة
    $('#categoryTree').on('contextmenu.jstree', function (e) {
        e.preventDefault();

        const tree = $.jstree.reference(this);
        const node = tree.get_node(e.target);

        if (!node || node.id === "#") return;

        ctxNodeId = node.id;
        ctxNodeText = node.text;

        const level = (node.data && node.data.level) ? node.data.level : 1;
        $('#ctxMenu .menu-item:first').toggle(level < 3);

        showContextMenu(e.clientX, e.clientY);
    });

    $(document).on('click', () => hideContextMenu());
}


function showContextMenu(x, y) {
    const menu = document.getElementById('ctxMenu');
    menu.style.display = 'block';
    menu.style.left = x + 'px';
    menu.style.top = y + 'px';
}

function hideContextMenu() {
    document.getElementById('ctxMenu').style.display = 'none';
}

function ctxAddChild() {
    hideContextMenu();
    openCreateModal(ctxNodeId, ctxNodeText);
}

function ctxEdit() {
    hideContextMenu();
    openEditModal(ctxNodeId, ctxNodeText);
}

function ctxDelete() {
    hideContextMenu();
    deleteCategory(ctxNodeId, ctxNodeText);
}

// CASCADING DROPDOWNS LOGIC
const level1Select = document.getElementById('level1');
const level2Select = document.getElementById('level2');
const container2 = document.getElementById('container-level2');
const selectedCatInput = document.getElementById('selectedCategoryId');
const pathDisplay = document.getElementById('fullPathDisplay');

function initCascadingDropdowns() {
    level1Select.addEventListener('change', (e) => handleSelectionChange(e.target.value, 'level2'));
    level2Select.addEventListener('change', () => updateFinalPath());
}

async function loadLevelOptions(parentId, dropdownId) {
    const dropdown = dropdownId === 'level1' ? level1Select : level2Select;

    try {
        const response = await fetch(`/Categories/GetFlatCategories`);
        const categories = await response.json();

        dropdown.innerHTML = `<option value="">${dropdownId === 'level1' ? '-- تصنيف رئيسي (مستوى أول) --' : '-- اختر المستوى الثاني --'}</option>`;

        if (categories && categories.length > 0) {
            categories.forEach(cat => {
                dropdown.add(new Option(cat.name, cat.id));
            });

            if (dropdownId === 'level2') {
                container2.classList.remove('d-none');
            }
        } else {
            if (dropdownId === 'level2') {
                container2.classList.add('d-none');
            }
        }
        updateFinalPath();
    } catch (error) {
        console.error(`Error loading ${dropdownId}:`, error);
    }
}

function handleSelectionChange(selectedId, nextLevelId) {
    if (nextLevelId === 'level2') {
        level2Select.innerHTML = '<option value="">-- اختر المستوى الثاني --</option>';
        container2.classList.add('d-none');
    }

    if (selectedId) {
        loadLevelOptions(selectedId, nextLevelId);
    } else {
        updateFinalPath();
    }
}

function updateFinalPath() {
    let pathArr = [];
    let finalId = "";

    if (level1Select.value) {
        pathArr.push(level1Select.options[level1Select.selectedIndex].text);
        finalId = level1Select.value;
    }
    if (level2Select.value && !container2.classList.contains('d-none')) {
        pathArr.push(level2Select.options[level2Select.selectedIndex].text);
        finalId = level2Select.value;
    }

    if (pathArr.length > 0) {
        pathDisplay.innerText = pathArr.join(' / ');
        selectedCatInput.value = finalId;
    } else {
        pathDisplay.innerText = 'تصنيف رئيسي (مستوى أول)';
        selectedCatInput.value = '';
    }
}

// MODAL OPERATIONS

// Open modal for Creating (Can be triggered from Main Button or Context Menu)
function openCreateModal(parentId = null, parentName = null) {
    $('#editId').val('');
    $('#catName').val('').removeClass('is-invalid');
    $('#catDesc').val('');
    $('#modalTitle').text('إضافة تصنيف');
    $('#modalSaveBtn').text('إضافة');

    if (parentId && parentName) {
        // User right-clicked tree -> Add Sub-category (Lock the parent, hide dropdowns)
        $('#editParentId').val(parentId);
        $('#parentSelectionArea').hide();
        $('#parentInfo').show();
        $('#parentLabel').text(parentName);
    } else {
        // User clicked main "Add" button -> Use Cascading Dropdowns
        $('#editParentId').val('');
        $('#parentInfo').hide();
        $('#parentSelectionArea').show();

        // Reset Dropdowns
        level1Select.value = '';
        container2.classList.add('d-none');
        selectedCatInput.value = '';
        pathDisplay.innerText = 'تصنيف رئيسي (مستوى أول)';

        // Load Level 1 Data
        loadLevelOptions(null, 'level1');
    }

    new bootstrap.Modal('#catModal').show();
}

// Open modal for Editing
function openEditModal(nodeId, nodeName) {
    $('#editId').val(nodeId);
    $('#editParentId').val('');
    $('#catName').val(nodeName).removeClass('is-invalid');
    $('#catDesc').val('');
    $('#modalTitle').text('تعديل التصنيف');
    $('#modalSaveBtn').text('حفظ التعديلات');

    // Hide parent selection on edit (assuming moving parents is done elsewhere or not allowed here)
    $('#parentSelectionArea').hide();
    $('#parentInfo').hide();

    new bootstrap.Modal('#catModal').show();
}

// Save Category (Create or Edit)
async function saveCategory() {
    const id = $('#editId').val();
    const name = $('#catName').val().trim();
    const description = $('#catDesc').val().trim();

    if (!name) {
        $('#catName').addClass('is-invalid');
        $('#catNameErr').text('اسم التصنيف مطلوب');
        return;
    }
    $('#catName').removeClass('is-invalid');

    const isEdit = !!id;
    // Determine the parentId based on how the modal was opened
    let finalParentId = null;
    if (!isEdit) {
        if ($('#editParentId').val()) {
            finalParentId = $('#editParentId').val(); // From Tree Context Menu
        } else {
            finalParentId = selectedCatInput.value || null; // From Dropdowns
        }
    }

    const url = isEdit ? `/Categories/Update/${id}` : '/Categories/Create';
    const method = isEdit ? 'PUT' : 'POST';
    const body = {
        name,
        description,
        parentCategoryId: finalParentId
    };

    try {
        const res = await fetch(url, {
            method,
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': antiForgery()
            },
            body: JSON.stringify(body)
        });

        const data = await res.json();

        if (res.ok && data.success) {
            bootstrap.Modal.getInstance('#catModal')?.hide();
            toastSuccess(data.message || 'تم الحفظ بنجاح');
            refreshTree(finalParentId);
        } else {
            toastError(data.message || 'حدث خطأ أثناء الحفظ');
        }
    } catch {
        toastError('فشل الاتصال بالخادم');
    }
}

// Delete Category
async function deleteCategory(nodeId, nodeName) {
    const confirmed = await Swal.fire({
        title: 'تأكيد الحذف',
        html: `هل تريد حذف التصنيف <strong>${nodeName}</strong>؟`,
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#dc2626',
        cancelButtonText: 'إلغاء',
        confirmButtonText: 'حذف'
    });

    if (!confirmed.isConfirmed) return;

    try {
        const res = await fetch(`/Categories/Delete/${nodeId}`, {
            method: 'DELETE',
            headers: { 'RequestVerificationToken': antiForgery() }
        });

        const data = await res.json();

        if (res.ok && data.success) {
            toastSuccess(data.message);
            $('#categoryTree').jstree('delete_node', nodeId);

            if (currentCategoryId === nodeId) {
                clearProducts();
            }
        } else {
            toastError(data.message || 'لا يمكن حذف هذا التصنيف');
        }
    } catch {
        toastError('فشل الاتصال بالخادم');
    }
}

// UTILITIES
function refreshTree(parentId) {
    const tree = $('#categoryTree').jstree(true);
    if (!parentId) {
        tree.refresh();
    } else {
        const node = tree.get_node(parentId);
        if (node) tree.refresh_node(node);
        else tree.refresh();
    }
}

async function loadProducts(catId, catName) {
    const $grid = $('#productsGrid');
    $grid.html(`
        <div class="state-box">
            <div class="spinner-border text-primary mb-3" role="status"></div>
            <p>جاري تحميل المنتجات...</p>
        </div>`);

    $('#panelTitle').html(`<i class="fas fa-boxes me-2"></i>${catName}`);
    $('#productCount').text('');

    try {
        const res = await fetch(`/Categories/GetCategoryProducts?id=${catId}`);
        const data = await res.json();

        if (!res.ok) throw new Error();

        const products = data.products || [];
        $('#productCount').text(`${products.length} منتج`);
        $grid.empty();

        if (products.length === 0) {
            $grid.html(`
                <div class="state-box">
                    <i class="fas fa-box-open"></i>
                    <p>لا توجد منتجات في هذا التصنيف</p>
                </div>`);
            return;
        }

        products.forEach(p => $grid.append(buildProductCard(p)));
    } catch {
        $grid.html(`
            <div class="state-box">
                <i class="fas fa-exclamation-circle text-danger"></i>
                <p class="text-danger">فشل تحميل المنتجات</p>
            </div>`);
    }
}

function clearProducts() {
    currentCategoryId = null;
    $('#panelTitle').html('<i class="fas fa-boxes me-2"></i>اختر تصنيفاً لعرض المنتجات');
    $('#productCount').text('');
    $('#productsGrid').html(`
        <div class="state-box">
            <i class="fas fa-hand-pointer"></i>
            <p>اضغط على أي تصنيف لعرض منتجاته</p>
        </div>`);
}

function buildProductCard(p) {

    const price = p.price || p.salePrice || 0;
    return `
        <div class="prod-card">
            <div class="prod-icon"><i class="fas fa-box"></i></div>
            <div class="prod-name" title="${escHtml(p.name)}">${escHtml(p.name)}</div>
            <div class="prod-sku">كود: ${escHtml(p.code || p.sku || 'N/A')}</div>
            <div class="prod-price">${price.toLocaleString('ar-EG')} ج.م</div>
            <a href="/Products/Edit/${p.id}" class="btn-edit">
                <i class="fas fa-edit me-1"></i>تعديل
            </a>
        </div>`;
}

function escHtml(s) {
    return String(s)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;');
}

function toastSuccess(msg) {
    Swal.fire({ toast: true, position: 'top-end', icon: 'success', title: msg, showConfirmButton: false, timer: 2500 });
}

function toastError(msg) {
    Swal.fire({ toast: true, position: 'top-end', icon: 'error', title: msg, showConfirmButton: false, timer: 3500 });
}