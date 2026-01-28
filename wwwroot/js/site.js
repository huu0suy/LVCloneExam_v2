// Minimal client-side helpers (optional)
(function(){
  // Auto-hide toast
  const toast = document.querySelector('.lv-toast');
  if (toast) {
    const closeBtn = toast.querySelector('.lv-toast__close');
    if (closeBtn) closeBtn.addEventListener('click', () => toast.remove());

    setTimeout(() => {
      toast.classList.add('is-hide');
      setTimeout(() => toast.remove(), 240);
    }, 3500);
  }

  // ==============================
  // Drawer menu (header "Menu")
  // ==============================
  const navDrawer = document.getElementById('lvNav');
  const navButtons = document.querySelectorAll('.lv-js-nav-open');

  function setNavExpanded(isOpen){
    navButtons.forEach(b => {
      b.classList.toggle('is-open', isOpen);
      b.setAttribute('aria-expanded', isOpen ? 'true' : 'false');
    });
  }

  function openNav(e){
    if (e) e.preventDefault();
    if (!navDrawer) return;
    if (navDrawer.classList.contains('is-open')) {
      closeNav();
      return;
    }
    navDrawer.classList.add('is-open');
    navDrawer.setAttribute('aria-hidden', 'false');
    document.body.classList.add('lv-noscroll');
    setNavExpanded(true);
  }

  function closeNav(){
    if (!navDrawer) return;
    navDrawer.classList.remove('is-open');
    navDrawer.setAttribute('aria-hidden', 'true');
    document.body.classList.remove('lv-noscroll');
    setNavExpanded(false);
  }

  navButtons.forEach(btn => btn.addEventListener('click', openNav));

  if (navDrawer) {
    navDrawer.querySelectorAll('[data-lv-nav-close]').forEach(btn => {
      btn.addEventListener('click', closeNav);
    });
  }

  // ==============================
  // Header search modal + suggest
  // ==============================
  const modal = document.getElementById('lvSearch');
  const input = document.getElementById('lvSearchInput');
  const suggestBox = document.getElementById('lvSearchSuggest');

  function openSearch(e){
    if (e) e.preventDefault();
    // Avoid stacking drawer + modal
    closeNav();
    if (!modal) return;
    modal.classList.add('is-open');
    modal.setAttribute('aria-hidden', 'false');
    // small delay for iOS
    setTimeout(() => input && input.focus(), 40);
  }

  function closeSearch(){
    if (!modal) return;
    modal.classList.remove('is-open');
    modal.setAttribute('aria-hidden', 'true');
    if (suggestBox) suggestBox.innerHTML = '';
  }

  document.querySelectorAll('.lv-js-search-open').forEach(btn => {
    btn.addEventListener('click', openSearch);
  });

  if (modal) {
    modal.querySelectorAll('[data-lv-search-close]').forEach(btn => {
      btn.addEventListener('click', closeSearch);
    });
  }

  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') {
      closeSearch();
      closeNav();
    }
  });

  // Suggest
  let suggestTimer = null;
  let abortCtrl = null;

  function escapeHtml(str){
    return String(str || '')
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  }

  function formatVnd(v){
    try{
      return new Intl.NumberFormat('vi-VN').format(v) + ' đ';
    }catch{
      return (v ?? '') + ' đ';
    }
  }

  async function fetchSuggest(term){
    if (!suggestBox) return;
    if (abortCtrl) abortCtrl.abort();
    abortCtrl = new AbortController();
    try{
      const url = `/api/search/suggest?term=${encodeURIComponent(term)}&limit=8`;
      const res = await fetch(url, { signal: abortCtrl.signal });
      if (!res.ok) return;
      const data = await res.json();

      if (!Array.isArray(data) || data.length === 0){
        suggestBox.innerHTML = `<div class="lv-search__empty">Không có gợi ý phù hợp.</div>`;
        return;
      }

      suggestBox.innerHTML = data.map(x => {
        const name = escapeHtml(x.name);
        const cat = escapeHtml(x.category);
        const price = formatVnd(x.price);
        const img = escapeHtml(x.image);
        const href = `/product/${encodeURIComponent(x.slug)}`;
        return `
          <a class="lv-suggest-item" href="${href}">
            <img src="${img}" alt="${name}" loading="lazy" />
            <div class="lv-suggest-item__meta">
              <div class="lv-suggest-item__name">${name}</div>
              <div class="lv-suggest-item__sub">${cat}</div>
            </div>
            <div class="lv-suggest-item__price">${price}</div>
          </a>
        `;
      }).join('');
    }catch(err){
      // ignore abort
    }
  }

  if (input && suggestBox){
    input.addEventListener('input', () => {
      clearTimeout(suggestTimer);
      const term = input.value.trim();

      if (term.length < 2){
        suggestBox.innerHTML = '';
        return;
      }

      suggestTimer = setTimeout(() => fetchSuggest(term), 180);
    });
  }

  // ==============================
  // Loading state for form submit
  // ==============================
  document.querySelectorAll('form[data-lv-loading]').forEach(form => {
    form.addEventListener('submit', () => {
      // Avoid locking the form if browser validation blocks submit
      if (typeof form.checkValidity === 'function' && !form.checkValidity()) return;

      const btn = form.querySelector('button[type="submit"]');
      if (!btn) return;

      const loadingText = btn.getAttribute('data-loading-text');
      if (loadingText){
        btn.setAttribute('data-original-text', btn.innerHTML);
        btn.innerHTML = loadingText;
      }

      btn.classList.add('is-loading');
      btn.disabled = true;
    });
  });

  // ==============================
  // Checkout: quote (shipping + coupon)
  // ==============================
  const couponInput = document.querySelector('input[name="CouponCode"]');
  const cityInput = document.querySelector('input[name="City"]');
  const districtInput = document.querySelector('input[name="District"]');
  const applyCouponBtn = document.querySelector('.lv-js-apply-coupon');

  const elSubtotal = document.getElementById('lvSubtotal');
  const elDiscountRow = document.getElementById('lvDiscountRow');
  const elDiscount = document.getElementById('lvDiscount');
  const elShipping = document.getElementById('lvShipping');
  const elTotal = document.getElementById('lvTotal');
  const elCouponMsg = document.getElementById('lvCouponMsg');

  async function refreshQuote(){
    if (!elSubtotal || !elShipping || !elTotal) return;

    const params = new URLSearchParams();
    if (couponInput && couponInput.value.trim()) params.set('couponCode', couponInput.value.trim());
    if (cityInput && cityInput.value.trim()) params.set('city', cityInput.value.trim());
    if (districtInput && districtInput.value.trim()) params.set('district', districtInput.value.trim());

    try{
      const res = await fetch(`/Checkout/Quote?${params.toString()}`);
      if (!res.ok) return;
      const data = await res.json();

      elSubtotal.textContent = formatVnd(data.subtotal || 0);

      const disc = Number(data.discount || 0);
      if (elDiscount && elDiscountRow){
        if (disc > 0){
          elDiscountRow.style.display = '';
          elDiscount.textContent = '-' + formatVnd(disc);
        } else {
          elDiscountRow.style.display = 'none';
        }
      }

      elShipping.textContent = formatVnd(data.shipping || 0);
      elTotal.textContent = formatVnd(data.total || 0);

      if (elCouponMsg){
        const msg = data.message;
        if (msg){
          elCouponMsg.style.display = '';
          elCouponMsg.textContent = msg;
        } else {
          elCouponMsg.style.display = 'none';
          elCouponMsg.textContent = '';
        }
      }
    }catch(err){
      // ignore
    }
  }

  if (applyCouponBtn) applyCouponBtn.addEventListener('click', refreshQuote);
  if (couponInput) couponInput.addEventListener('keydown', (e) => { if (e.key === 'Enter') { e.preventDefault(); refreshQuote(); } });
  if (cityInput) cityInput.addEventListener('blur', refreshQuote);
  if (districtInput) districtInput.addEventListener('blur', refreshQuote);
})();
