/* Progressive enhancement only. Prices, cart, orders and reports come from MVC. */
(() => {
  'use strict';

  const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
  const number = new Intl.NumberFormat('en-US', { maximumFractionDigits: 2 });
  const money = value => `${number.format(value)} ج.م`;
  const selectAll = (selector, root = document) => Array.from(root.querySelectorAll(selector));
  const delay = ms => new Promise(resolve => setTimeout(resolve, reducedMotion.matches ? 1 : ms));

  function animateClass(element, name) {
    if (!element || reducedMotion.matches) return;
    element.classList.remove(name);
    void element.offsetWidth;
    element.classList.add(name);
    element.addEventListener('animationend', () => element.classList.remove(name), { once: true });
  }

  function dismissToast(toast) {
    if (!toast || toast.classList.contains('is-leaving')) return;
    toast.classList.add('is-leaving');
    delay(120).then(() => toast.remove());
  }

  function scheduleToast(toast) {
    let timer;
    const start = () => { clearTimeout(timer); timer = setTimeout(() => dismissToast(toast), 5000); };
    toast.addEventListener('pointerenter', () => clearTimeout(timer));
    toast.addEventListener('pointerleave', start);
    toast.addEventListener('focusin', () => clearTimeout(timer));
    toast.addEventListener('focusout', start);
    start();
  }

  function showToast(value) {
    const region = document.getElementById('toast-region');
    if (!region || typeof value !== 'string') return;
    const separator = value.indexOf('|');
    const type = value.slice(0, separator) === 'success' ? 'success' : 'error';
    const toast = document.createElement('div');
    toast.className = `toast is-${type}`;
    toast.setAttribute('role', 'status');
    const message = document.createElement('span');
    message.textContent = separator < 0 ? value : value.slice(separator + 1);
    const close = document.createElement('button');
    close.type = 'button';
    close.className = 'toast-dismiss';
    close.dataset.toastDismiss = '';
    close.setAttribute('aria-label', 'اقفل الرسالة');
    close.textContent = '✕';
    toast.append(message, close);
    region.append(toast);
    selectAll('.toast', region).slice(0, -3).forEach(old => dismissToast(old));
    scheduleToast(toast);
  }
  selectAll('[data-toast]').forEach(scheduleToast);

  const drawer = document.getElementById('cart-drawer');
  const backdrop = document.getElementById('drawer-backdrop');
  let previousFocus;
  let drawerOpen = false;
  let drawerVersion = 0;
  let inertElements = [];

  function openDrawer(trigger) {
    if (!drawer || !backdrop || drawerOpen) return;
    drawerOpen = true;
    drawerVersion++;
    previousFocus = trigger || document.activeElement;
    drawer.hidden = backdrop.hidden = false;
    drawer.setAttribute('aria-hidden', 'false');
    document.body.classList.add('drawer-active');
    inertElements = selectAll('body > header, body > main, body > footer, body > .mobile-cart-bar');
    inertElements.forEach(el => { el.inert = true; });
    selectAll('[data-drawer-open]').forEach(el => el.setAttribute('aria-expanded', 'true'));
    void drawer.offsetWidth;
    drawer.classList.add('is-open');
    backdrop.classList.add('is-open');
    drawer.querySelector('[data-drawer-close]').focus();
  }

  async function closeDrawer() {
    if (!drawerOpen) return;
    drawerOpen = false;
    const version = ++drawerVersion;
    drawer.classList.remove('is-open');
    backdrop.classList.remove('is-open');
    drawer.setAttribute('aria-hidden', 'true');
    inertElements.forEach(el => { el.inert = false; });
    document.body.classList.remove('drawer-active');
    selectAll('[data-drawer-open]').forEach(el => el.setAttribute('aria-expanded', 'false'));
    previousFocus?.focus();
    await delay(240);
    if (version === drawerVersion && !drawerOpen) drawer.hidden = backdrop.hidden = true;
  }

  document.addEventListener('click', event => {
    const opener = event.target.closest('[data-drawer-open]');
    if (opener && drawer && !event.ctrlKey && !event.metaKey && !event.shiftKey && event.button === 0) {
      event.preventDefault();
      openDrawer(opener);
    }
    if (event.target.closest('[data-drawer-close]') || event.target === backdrop) closeDrawer();
    if (event.target.closest('[data-toast-dismiss]')) dismissToast(event.target.closest('.toast'));
    if (event.target.closest('[data-print]')) window.print();
  });

  document.addEventListener('keydown', event => {
    if (!drawerOpen) return;
    if (event.key === 'Escape') { event.preventDefault(); closeDrawer(); }
    if (event.key !== 'Tab') return;
    const focusable = selectAll('a[href], button:not(:disabled), input:not([type="hidden"]):not(:disabled), [tabindex="0"]', drawer)
      .filter(el => el.getClientRects().length > 0);
    const first = focusable[0];
    const last = focusable.at(-1);
    if (event.shiftKey && (document.activeElement === first || document.activeElement === drawer)) {
      event.preventDefault(); last?.focus();
    } else if (!event.shiftKey && document.activeElement === last) {
      event.preventDefault(); first?.focus();
    }
  });

  const runningCounts = new Map();
  function countUp(element) {
    const target = Number(element.dataset.countUp);
    if (!Number.isFinite(target) || reducedMotion.matches) return;
    const start = performance.now();
    function frame(now) {
      const progress = Math.min(1, (now - start) / 480);
      element.textContent = number.format(target * (1 - Math.pow(1 - progress, 3)));
      if (progress < 1 && !reducedMotion.matches) runningCounts.set(element, requestAnimationFrame(frame));
      else { element.textContent = number.format(target); runningCounts.delete(element); }
    }
    runningCounts.set(element, requestAnimationFrame(frame));
  }
  reducedMotion.addEventListener('change', () => {
    if (reducedMotion.matches) {
      runningCounts.forEach((frame, element) => {
        cancelAnimationFrame(frame);
        element.textContent = number.format(Number(element.dataset.countUp));
      });
      runningCounts.clear();
    }
  });

  selectAll('[data-stagger]').forEach(group => {
    Array.from(group.children).forEach((child, index) => child.classList.add('fade-up', `stagger-${Math.min(index, 5)}`));
  });
  const reveal = element => {
    if (element.classList.contains('fade-up')) element.classList.add('is-visible');
    if (element.classList.contains('street-sign')) animateClass(element, 'sign-enter');
    if (element.hasAttribute('data-count-up')) countUp(element);
  };
  if ('IntersectionObserver' in window) {
    const observer = new IntersectionObserver(entries => {
      entries.forEach(entry => {
        if (!entry.isIntersecting) return;
        reveal(entry.target);
        observer.unobserve(entry.target);
      });
    }, { threshold: .08 });
    selectAll('.fade-up, .street-sign, [data-count-up]').forEach(el => observer.observe(el));
    document.documentElement.classList.add('motion-ready');
  } else {
    selectAll('.fade-up').forEach(el => el.classList.add('is-visible'));
  }
  selectAll('.street-sign').forEach(sign => {
    sign.addEventListener('pointerenter', () => animateClass(sign, 'sign-wiggle'));
  });

  const takeaway = document.querySelector('input[name="IsTakeaway"][type="checkbox"]');
  const table = document.querySelector('input[name="TableNumber"]');
  if (takeaway && table) {
    const sync = () => { table.disabled = takeaway.checked; table.required = !takeaway.checked; };
    takeaway.addEventListener('change', sync);
    sync();
  }

  const pin = document.querySelector('input[name="Pin"]');
  if (pin) {
    const sync = () => selectAll('.pin-dot').forEach((dot, index) => dot.classList.toggle('is-filled', index < pin.value.length));
    pin.addEventListener('input', sync);
    document.querySelector('[data-pin-keypad]')?.addEventListener('click', event => {
      const key = event.target.closest('[data-pin-key]')?.dataset.pinKey;
      if (!key) return;
      if (key === 'clear') pin.value = '';
      else if (key === 'back') pin.value = pin.value.slice(0, -1);
      else if (pin.value.length < pin.maxLength) pin.value += key;
      sync();
      pin.focus();
    });
    sync();
  }

  const chips = selectAll('[data-category-chip]');
  chips.forEach(chip => chip.addEventListener('click', event => {
    if (event.ctrlKey || event.metaKey || event.shiftKey) return;
    event.preventDefault();
    const key = chip.dataset.categoryChip;
    chips.forEach(other => {
      other.classList.toggle('is-active', other === chip);
      if (other === chip) other.setAttribute('aria-current', 'true');
      else other.removeAttribute('aria-current');
    });
    selectAll('[data-category-group]').forEach(group => {
      group.hidden = key !== 'all' && group.dataset.categoryGroup !== key;
    });
    selectAll('#menu-section > .street-sign--full').forEach(sign => { sign.hidden = key !== 'all'; });
  }));

  async function updateCart(result, form) {
    const containers = selectAll('[data-cart-items-container]');
    const activeContainer = document.activeElement?.closest('[data-cart-items-container]');
    const containerIndex = containers.indexOf(activeContainer);
    const itemId = form.querySelector('[name="itemId"]')?.value;
    const activeAction = form.action;
    const line = form.closest('.cart-line');
    const oldIds = new Set(selectAll('.cart-line', containers[0] || document.createElement('div')).map(el => el.dataset.itemId));
    const deleting = line && (form.action.endsWith('/Remove') || (form.action.endsWith('/Decrease') && line.dataset.quantity === '1'));
    if (result.ok && deleting) { animateClass(line, 'line-exit'); await delay(120); }
    containers.forEach(container => {
      container.innerHTML = result.linesHtml;
      selectAll('.cart-line', container).filter(el => !oldIds.has(el.dataset.itemId)).forEach(el => animateClass(el, 'line-enter'));
    });
    selectAll('[data-cart-count]').forEach(el => {
      el.textContent = number.format(result.count);
      if (result.ok) animateClass(el, 'badge-bump');
    });
    selectAll('[data-cart-total]').forEach(el => { el.textContent = money(result.total); if (result.ok) animateClass(el, 'price-pop'); });
    selectAll('[data-checkout-submit]').forEach(el => { el.disabled = result.count === 0; });
    if (containerIndex >= 0) {
      const container = containers[containerIndex];
      const newForm = selectAll('form', container).find(candidate => candidate.action === activeAction && candidate.querySelector('[name="itemId"]')?.value === itemId);
      (newForm?.querySelector('button') || container.querySelector('button, a') || drawer?.querySelector('[data-drawer-close]'))?.focus();
    }
    if (result.ok && form.action.endsWith('/Add')) {
      const button = form.querySelector('button');
      const original = button.textContent;
      button.textContent = 'اتضاف';
      animateClass(form.closest('article')?.querySelector('.item-price'), 'price-pop');
      setTimeout(() => { button.textContent = original; }, 900);
    }
    showToast(result.toast);
  }

  async function updateBoard(result) {
    const board = document.querySelector('[data-orders-board]');
    const before = new Map(selectAll('.order-card', board).map(el => [el.dataset.orderId, el.getBoundingClientRect()]));
    const old = board.querySelector(`[data-order-id="${Number(result.id)}"]`);
    const template = document.createElement('template');
    template.innerHTML = result.cardHtml;
    const card = template.content.firstElementChild;
    if (card) {
      const column = selectAll('[data-kanban-col]', board).find(el => el.dataset.kanbanCol === result.status);
      old?.remove();
      const following = selectAll('.order-card', column).find(el => Number(el.dataset.orderId) > Number(result.id));
      column.insertBefore(card, following || column.querySelector('[data-column-empty]'));
      animateClass(column.querySelector('.status-pill'), 'status-slam');
    } else {
      if (old && !reducedMotion.matches) {
        await old.animate([{ opacity: 1 }, { opacity: 0 }], { duration: 120 }).finished;
      }
      old?.remove();
    }
    Object.entries(result.counts).forEach(([status, count]) => {
      board.querySelector(`[data-column-count="${status}"]`).textContent = number.format(count);
      board.querySelector(`[data-column-empty="${status}"]`).hidden = count !== 0;
    });
    if (!reducedMotion.matches) {
      selectAll('.order-card', board).forEach(el => {
        const first = before.get(el.dataset.orderId);
        if (!first) return;
        const last = el.getBoundingClientRect();
        const x = first.left - last.left;
        const y = first.top - last.top;
        if (x || y) el.animate([{ transform: `translate(${x}px, ${y}px)` }, { transform: 'translate(0, 0)' }], { duration: 240, easing: 'cubic-bezier(.2,.8,.2,1)' });
      });
    }
    document.querySelector('[data-board-announcement]').textContent = result.toast.slice(result.toast.indexOf('|') + 1);
    (card?.querySelector('button, a') || board.querySelector('a, button'))?.focus();
    showToast(result.toast);
  }

  selectAll('.order-card[data-status="New"]').forEach(card => {
    const timestamp = card.dataset.createdAt;
    const utc = /Z$|[+-]\d\d:\d\d$/.test(timestamp) ? timestamp : timestamp + 'Z';
    const age = Date.now() - new Date(utc).getTime();
    if (!reducedMotion.matches && age >= 0 && age < 120000) card.classList.add('is-recent');
  });

  // Serialize mutations so two fast clicks cannot overwrite the session cart.
  let mutationQueue = Promise.resolve();
  document.addEventListener('submit', event => {
    const form = event.target.closest('form[data-ajax]');
    if (!form || !window.fetch || (form.dataset.ajax === 'staff' && !document.querySelector('[data-orders-board]'))) return;
    event.preventDefault();
    if (form.dataset.busy === 'true') return;
    form.dataset.busy = 'true';
    form.setAttribute('aria-busy', 'true');
    const buttons = selectAll('button[type="submit"]', form);
    buttons.forEach(button => { button.disabled = true; });
    const data = new FormData(form);
    mutationQueue = mutationQueue.then(async () => {
      let result;
      try {
        const response = await fetch(form.action, {
          method: 'POST', body: data, credentials: 'same-origin',
          headers: { 'X-Requested-With': 'XMLHttpRequest', 'Accept': 'application/json' }
        });
        if (!response.ok || !response.headers.get('content-type')?.includes('application/json')) throw new Error('Native form fallback');
        result = await response.json();
      } catch {
        buttons.forEach(button => { button.disabled = false; });
        HTMLFormElement.prototype.submit.call(form);
        return;
      }
      try {
        if (form.dataset.ajax === 'cart') await updateCart(result, form);
        else await updateBoard(result);
      } finally {
        form.dataset.busy = 'false';
        form.removeAttribute('aria-busy');
        buttons.forEach(button => { button.disabled = false; });
      }
    }).catch(() => { window.location.reload(); });
  });
})();
