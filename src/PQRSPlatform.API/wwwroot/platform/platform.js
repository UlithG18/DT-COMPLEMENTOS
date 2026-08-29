(function () {
  'use strict';

  const TOKEN_KEY = 'pqrs_token';
  const USER_KEY = 'pqrs_user';
  const TENANT_KEY = 'pqrs_tenant_id';
  const PLATFORM_TENANT = 'c0ffee00-1234-4000-8000-000000000001';
  const session = readSession();

  if (!session || session.user.role !== 'SuperAdmin') {
    window.location.replace('/auth/index.html?v=3');
    return;
  }

  const state = { tenants: [] };
  const el = {
    sidebar: document.getElementById('platformSidebar'), pageTitle: document.getElementById('platformPageTitle'), navLinks: document.querySelectorAll('[data-section]'), sections: document.querySelectorAll('.platform-section'), flash: document.getElementById('platformFlash'), tenantList: document.getElementById('tenantList'), tenantCount: document.getElementById('tenantCount'), tenantNavCount: document.getElementById('tenantNavCount'), total: document.getElementById('platformTotal'), active: document.getElementById('platformActive'), latest: document.getElementById('platformLatest'), form: document.getElementById('tenantForm'), feedback: document.getElementById('tenantFeedback'), createdResult: document.getElementById('createdResult')
  };

  function readSession() {
    try {
      const token = localStorage.getItem(TOKEN_KEY);
      const user = JSON.parse(localStorage.getItem(USER_KEY) || 'null');
      const tenantId = localStorage.getItem(TENANT_KEY);
      return token && user && tenantId ? { token, user, tenantId } : null;
    } catch (_) { return null; }
  }

  function escapeHtml(value) { return String(value ?? '').replace(/[&<>'"]/g, (character) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', "'": '&#39;', '"': '&quot;' }[character])); }
  function initials(value) { return String(value || 'W').split(/\s+/).slice(0, 2).map((part) => part[0]).join('').toUpperCase(); }
  function showFlash(message) { el.flash.textContent = message; el.flash.classList.add('is-visible'); window.clearTimeout(showFlash.timer); showFlash.timer = window.setTimeout(() => el.flash.classList.remove('is-visible'), 3500); }
  async function parseError(response) { try { const data = await response.json(); return data.message || data.title || 'The request could not be completed.'; } catch (_) { return 'The request could not be completed.'; } }

  async function apiRequest(path, options) {
    const response = await fetch(`${window.location.origin}${path}`, { ...options, headers: { Accept: 'application/json', 'Content-Type': 'application/json', Authorization: `Bearer ${session.token}`, 'X-Tenant-Id': PLATFORM_TENANT, ...(options?.headers || {}) } });
    if (response.status === 401 || response.status === 403) { showFlash(response.status === 403 ? 'SuperAdmin access is required.' : 'Your session expired.'); throw new Error('Authentication failed.'); }
    if (!response.ok) throw new Error(await parseError(response));
    return response.status === 204 ? null : response.json();
  }

  function showSection(section) { el.sections.forEach((item) => item.classList.toggle('is-active', item.id === `platform${section[0].toUpperCase()}${section.slice(1)}`)); el.navLinks.forEach((link) => link.classList.toggle('is-active', link.dataset.section === section)); el.pageTitle.textContent = section === 'tenants' ? 'Workspaces' : 'Overview'; el.sidebar.classList.remove('is-open'); }

  function renderTenants() {
    el.tenantCount.textContent = `${state.tenants.length} workspace${state.tenants.length === 1 ? '' : 's'}`;
    el.tenantNavCount.textContent = state.tenants.length;
    el.total.textContent = state.tenants.length;
    el.active.textContent = state.tenants.filter((tenant) => tenant.isActive).length;
    const latest = [...state.tenants].sort((a, b) => new Date(b.createdAt) - new Date(a.createdAt))[0];
    el.latest.textContent = latest?.name || '--';
    if (!state.tenants.length) { el.tenantList.innerHTML = '<p class="empty-state">No workspaces have been provisioned yet.</p>'; return; }
    el.tenantList.innerHTML = state.tenants.map((tenant) => `<div class="tenant-item"><div class="tenant-avatar">${escapeHtml(initials(tenant.name))}</div><div class="tenant-info"><strong>${escapeHtml(tenant.name)}</strong><span>${escapeHtml(tenant.slug)} · ${escapeHtml((tenant.allowedDomains || []).join(', ') || 'No domains configured')}</span></div><span class="tenant-active"><span></span>${tenant.isActive ? 'Active' : 'Inactive'}</span></div>`).join('');
  }

  async function loadTenants() { try { state.tenants = await apiRequest('/api/v1/platform/tenants'); renderTenants(); } catch (error) { el.tenantList.innerHTML = `<p class="empty-state">${escapeHtml(error.message)}</p>`; } }

  async function createTenant(event) {
    event.preventDefault();
    const button = document.getElementById('createTenantButton'); button.disabled = true; el.feedback.textContent = '';
    const domains = document.getElementById('tenantDomains').value.split(',').map((domain) => domain.trim()).filter(Boolean);
    const body = { name: document.getElementById('tenantName').value.trim(), slug: document.getElementById('tenantSlug').value.trim(), allowedDomains: domains, adminFullName: document.getElementById('adminFullName').value.trim(), adminEmail: document.getElementById('adminEmail').value.trim(), adminPassword: document.getElementById('adminPassword').value };
    try { const result = await apiRequest('/api/v1/platform/tenants', { method: 'POST', body: JSON.stringify(body) }); document.getElementById('createdTenantName').textContent = result.name; document.getElementById('createdTenantId').textContent = result.tenantId; document.getElementById('createdApiKey').textContent = result.apiKey; document.getElementById('createdAdminEmail').textContent = result.adminEmail; el.createdResult.hidden = false; el.form.reset(); await loadTenants(); showFlash('Workspace provisioned successfully.'); } catch (error) { el.feedback.textContent = error.message; } finally { button.disabled = false; }
  }

  function signOut() { localStorage.removeItem(TOKEN_KEY); localStorage.removeItem(USER_KEY); localStorage.removeItem(TENANT_KEY); window.location.replace('/auth/index.html?v=3'); }

  document.querySelectorAll('[data-section-target]').forEach((button) => button.addEventListener('click', () => showSection(button.dataset.sectionTarget)));
  el.navLinks.forEach((link) => link.addEventListener('click', () => showSection(link.dataset.section)));
  document.getElementById('refreshTenants').addEventListener('click', loadTenants);
  document.getElementById('clearTenant').addEventListener('click', () => { el.form.reset(); el.feedback.textContent = ''; });
  document.getElementById('closeCreatedResult').addEventListener('click', () => { el.createdResult.hidden = true; });
  document.getElementById('platformLogout').addEventListener('click', signOut);
  document.getElementById('platformMenu').addEventListener('click', () => el.sidebar.classList.toggle('is-open'));
  el.form.addEventListener('submit', createTenant);
  document.getElementById('platformUserName').textContent = session.user.fullName || session.user.email;
  document.getElementById('platformAvatar').textContent = initials(session.user.fullName);
  document.getElementById('platformTopAvatar').textContent = initials(session.user.fullName);
  loadTenants();
})();
