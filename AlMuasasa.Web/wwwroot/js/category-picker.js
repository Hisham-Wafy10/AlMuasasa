/**
 * category-picker.js
 * Modal اختيار التصنيف — 3 مستويات Cascading
 */

const CategoryPicker = (() => {

    let selectedId = null;
    let selectedPath = '';
    let onConfirmCallback = null;

    const el = id => document.getElementById(id);
    const els = () => ({
        level1: el('cpLevel1'),
        level2: el('cpLevel2'),
        level3: el('cpLevel3'),
        cont2: el('cpContainer2'),
        cont3: el('cpContainer3'),
        pathPreview: el('cpPathPreview'),
        pathText: el('cpPathText'),
        confirmBtn: el('cpConfirmBtn'),
    });

    // ── Helpers ────────────────────────────────────────────────
    function resetDropdown(sel, ph = '-- اختر --') {
        sel.innerHTML = `<option value="">${ph}</option>`;
    }
    function hide(e) { e.classList.add('d-none'); }
    function show(e) { e.classList.remove('d-none'); }

    function getLastSelectedId() {
        const e = els();
        if (e.level3.value && !e.cont3.classList.contains('d-none')) return e.level3.value;
        if (e.level2.value && !e.cont2.classList.contains('d-none')) return e.level2.value;
        return e.level1.value || null;
    }

    function buildPath() {
        const e = els(), parts = [];
        if (e.level1.value)
            parts.push(e.level1.options[e.level1.selectedIndex].text);
        if (e.level2.value && !e.cont2.classList.contains('d-none'))
            parts.push(e.level2.options[e.level2.selectedIndex].text);
        if (e.level3.value && !e.cont3.classList.contains('d-none'))
            parts.push(e.level3.options[e.level3.selectedIndex].text);
        return parts.join(' / ');
    }

    function updatePreview() {
        const e = els();
        const id = getLastSelectedId();
        const path = buildPath();

        if (id) {
            selectedId = id;
            selectedPath = path;
            e.pathText.textContent = path;
            show(e.pathPreview);
            e.confirmBtn.disabled = false;
        } else {
            selectedId = null;
            selectedPath = '';
            hide(e.pathPreview);
            e.confirmBtn.disabled = true;
        }
    }

    // ── API Call ───────────────────────────────────────────────
    // GET /Categories/GetFlatCategories        → Level 1 (بدون id = جذر)
    // GET /Categories/GetFlatCategories?id=xxx → أبناء هذا التصنيف
    // Response: [ { id: string, text: string, hasChildren: bool, level: int }, ... ]
    async function fetchChildren(parentId) {
        const url = parentId
            ? `/Categories/GetFlatCategories?id=${parentId}`
            : `/Categories/GetFlatCategories`;

        const res = await fetch(url);
        if (!res.ok) throw new Error(`HTTP ${res.status}`);

        const data = await res.json();

        // الـ API بيرجع array مباشرة
        if (Array.isArray(data)) return data;

        console.error('GetFlatCategories: response غير متوقع', data);
        return [];
    }

    async function populateDropdown(sel, parentId, placeholder) {
        resetDropdown(sel, '⏳ جارِ التحميل...');
        try {
            const items = await fetchChildren(parentId);
            resetDropdown(sel, placeholder);

            if (items.length === 0) {
                resetDropdown(sel, '-- لا توجد تصنيفات --');
                return;
            }

            items.forEach(item => {
                // الـ API بيرجع { id: string, text: string, hasChildren: bool }
                const opt = new Option(item.text, item.id);
                opt.dataset.hasChildren = item.hasChildren ? '1' : '0';
                sel.add(opt);
            });
        } catch (err) {
            console.error('populateDropdown error:', err);
            resetDropdown(sel, '⚠️ خطأ في التحميل');
        }
    }

    // ── Events ─────────────────────────────────────────────────
    function wireEvents() {
        const e = els();

        // Level 1 → يجيب Level 2
        e.level1.addEventListener('change', async () => {
            resetDropdown(e.level2);
            resetDropdown(e.level3);
            hide(e.cont2);
            hide(e.cont3);
            updatePreview();

            if (!e.level1.value) return;

            const opt = e.level1.options[e.level1.selectedIndex];
            if (opt.dataset.hasChildren === '1') {
                await populateDropdown(e.level2, e.level1.value, '-- اختر التصنيف الفرعي --');
                show(e.cont2);
            }
            updatePreview();
        });

        // Level 2 → يجيب Level 3
        e.level2.addEventListener('change', async () => {
            resetDropdown(e.level3);
            hide(e.cont3);
            updatePreview();

            if (!e.level2.value) return;

            const opt = e.level2.options[e.level2.selectedIndex];
            if (opt.dataset.hasChildren === '1') {
                await populateDropdown(e.level3, e.level2.value, '-- اختر التصنيف الدقيق --');
                show(e.cont3);
            }
            updatePreview();
        });

        // Level 3 → تحديث فقط
        e.level3.addEventListener('change', () => updatePreview());

        // زرار التأكيد
        e.confirmBtn.addEventListener('click', () => {
            if (!selectedId) return;

            if (typeof onConfirmCallback === 'function') {
                onConfirmCallback(selectedId, selectedPath);
            }

            bootstrap.Modal.getInstance(
                document.getElementById('categoryPickerModal')
            )?.hide();
        });
    }

    // ── Public: open ───────────────────────────────────────────
    async function open(onConfirm) {
        onConfirmCallback = onConfirm;
        selectedId = null;
        selectedPath = '';

        const e = els();
        resetDropdown(e.level1, '⏳ جارِ التحميل...');
        resetDropdown(e.level2);
        resetDropdown(e.level3);
        hide(e.cont2);
        hide(e.cont3);
        hide(e.pathPreview);
        e.confirmBtn.disabled = true;

        // افتح المودال أولاً عشان المستخدم يشوف التحميل
        new bootstrap.Modal(document.getElementById('categoryPickerModal')).show();

        // ثم جيب البيانات
        await populateDropdown(e.level1, null, '-- اختر التصنيف الرئيسي --');
    }

    // ── Init ───────────────────────────────────────────────────
    function init() { wireEvents(); }

    return { init, open };

})();

document.addEventListener('DOMContentLoaded', () => CategoryPicker.init());