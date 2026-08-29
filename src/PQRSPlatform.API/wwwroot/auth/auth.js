(function () {
  'use strict';

  const API_URL = window.location.origin.replace(/\/$/, '');
  const DEFAULT_TENANT = 'a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11';
  const PLATFORM_TENANT = 'c0ffee00-1234-4000-8000-000000000001';
  const TOKEN_KEY = 'pqrs_token';
  const USER_KEY = 'pqrs_user';
  const TENANT_KEY = 'pqrs_tenant_id';

  let mode = 'login';

  const elements = {
    form: document.getElementById('authForm'),
    modeButtons: Array.from(document.querySelectorAll('[data-mode]')),
    modeEyebrow: document.getElementById('modeEyebrow'),
    formTitle: document.getElementById('formTitle'),
    formSubtitle: document.getElementById('formSubtitle'),
    fullNameField: document.getElementById('fullNameField'),
    fullName: document.getElementById('fullName'),
    email: document.getElementById('email'),
    password: document.getElementById('password'),
    passwordNote: document.getElementById('passwordNote'),
    tenantId: document.getElementById('tenantId'),
    submitButton: document.getElementById('submitButton'),
    submitLabel: document.getElementById('submitLabel'),
    feedback: document.getElementById('feedback'),
    demoHint: document.getElementById('demoHint'),
    platformAccess: document.getElementById('platformAccess'),
    sessionPanel: document.getElementById('sessionPanel'),
    sessionTitle: document.getElementById('sessionTitle'),
    sessionEmail: document.getElementById('sessionEmail'),
    ticketList: document.getElementById('ticketList'),
    refreshTickets: document.getElementById('refreshTickets'),
    logoutButton: document.getElementById('logoutButton')
  };

  const statusNames = ['Open', 'In progress', 'Resolved', 'Escalated'];
  const priorityNames = ['Low', 'Medium', 'High', 'Critical'];

  function setMode(nextMode) {
    mode = nextMode;
    const registering = mode === 'register';

    elements.modeButtons.forEach((button) => {
      const active = button.dataset.mode === mode;
      button.classList.toggle('is-active', active);
      button.setAttribute('aria-selected', String(active));
    });

    elements.modeEyebrow.textContent = registering ? 'Create your workspace access' : 'Welcome back';
    elements.formTitle.textContent = registering ? 'Start with a clear queue' : 'Sign in to your workspace';
    elements.formSubtitle.textContent = registering
      ? 'Create an agent account and keep every customer request moving.'
      : 'Review your support queue and keep every request moving.';
    elements.fullNameField.hidden = !registering;
    elements.fullName.required = registering;
    elements.password.autocomplete = registering ? 'new-password' : 'current-password';
    elements.passwordNote.textContent = registering ? 'Use at least 8 characters' : 'Minimum 8 characters';
    elements.submitLabel.textContent = registering ? 'Create account' : 'Sign in';
    elements.demoHint.hidden = registering;
    setFeedback('');
  }

  function setFeedback(message, success) {
    elements.feedback.textContent = message;
    elements.feedback.classList.toggle('is-success', Boolean(success));
  }

  async function readError(response) {
    try {
      const payload = await response.json();
      return payload.message || payload.title || 'The request could not be completed.';
    } catch (_) {
      return 'The request could not be completed.';
    }
  }

  function getTenantId() {
    return elements.tenantId.value.trim() || DEFAULT_TENANT;
  }

  function getStoredSession() {
    try {
      return {
        token: localStorage.getItem(TOKEN_KEY),
        user: JSON.parse(localStorage.getItem(USER_KEY) || 'null'),
        tenantId: localStorage.getItem(TENANT_KEY)
      };
    } catch (_) {
      return { token: null, user: null, tenantId: null };
    }
  }

  function saveSession(payload, tenantId) {
    localStorage.setItem(TOKEN_KEY, payload.token);
    localStorage.setItem(USER_KEY, JSON.stringify(payload));
    localStorage.setItem(TENANT_KEY, tenantId);
  }

  function clearSession() {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    localStorage.removeItem(TENANT_KEY);
  }

  function showAuth() {
    elements.form.hidden = false;
    elements.modeButtons.forEach((button) => { button.hidden = false; });
    elements.demoHint.hidden = mode === 'register';
    elements.sessionPanel.hidden = true;
    setFeedback('');
  }

  function showSession(session) {
    elements.form.hidden = true;
    elements.modeButtons.forEach((button) => { button.hidden = true; });
    elements.demoHint.hidden = true;
    elements.sessionPanel.hidden = false;
    elements.sessionTitle.textContent = `Welcome, ${session.user?.fullName || 'agent'}`;
    elements.sessionEmail.textContent = `${session.user?.email || ''} · ${session.user?.role || 'Agent'}`;
    loadTickets(session);
  }

  function enumValue(value, names) {
    if (typeof value === 'number') return names[value] || 'Unknown';
    return value || 'Unknown';
  }

  function renderTickets(tickets) {
    if (!Array.isArray(tickets) || tickets.length === 0) {
      elements.ticketList.innerHTML = '<p class="empty-state">No tickets in this workspace yet.</p>';
      return;
    }

    elements.ticketList.innerHTML = tickets.slice(0, 5).map((ticket) => {
      const title = escapeHtml(ticket.title || 'Untitled ticket');
      const status = escapeHtml(enumValue(ticket.status, statusNames));
      const priority = escapeHtml(enumValue(ticket.priority, priorityNames));
      return `<article class="ticket-item"><span class="ticket-title">${title}</span><span class="ticket-meta"><span>${priority}</span><span class="ticket-status">${status}</span></span></article>`;
    }).join('');
  }

  function escapeHtml(value) {
    return String(value).replace(/[&<>'"]/g, (character) => ({
      '&': '&amp;', '<': '&lt;', '>': '&gt;', "'": '&#39;', '"': '&quot;'
    }[character]));
  }

  async function loadTickets(session) {
    elements.ticketList.innerHTML = '<p class="empty-state">Loading your queue...</p>';
    try {
      const response = await fetch(`${API_URL}/api/v1/tickets`, {
        headers: {
          Accept: 'application/json',
          Authorization: `Bearer ${session.token}`,
          'X-Tenant-Id': session.tenantId
        }
      });

      if (response.status === 401) {
        clearSession();
        showAuth();
        setFeedback('Your session expired. Please sign in again.');
        return;
      }
      if (!response.ok) throw new Error(await readError(response));
      renderTickets(await response.json());
    } catch (_) {
      elements.ticketList.innerHTML = '<p class="empty-state">Could not load the ticket queue.</p>';
    }
  }

  async function submitAuth(event) {
    event.preventDefault();
    if (!elements.form.reportValidity()) return;

    const tenantId = getTenantId();
    const registering = mode === 'register';
    const body = registering
      ? { email: elements.email.value.trim(), password: elements.password.value, fullName: elements.fullName.value.trim() }
      : { email: elements.email.value.trim(), password: elements.password.value };

    elements.submitButton.disabled = true;
    elements.submitLabel.textContent = registering ? 'Creating account...' : 'Signing in...';
    setFeedback('');

    try {
      const response = await fetch(`${API_URL}/api/v1/auth/${mode}`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-Tenant-Id': tenantId },
        body: JSON.stringify(body)
      });

      if (!response.ok) throw new Error(await readError(response));
      const payload = await response.json();
      saveSession(payload, tenantId);
      window.location.replace(payload.role === 'SuperAdmin' ? '/platform/index.html' : '/dashboard/index.html');
    } catch (error) {
      setFeedback(error.message || 'The request could not be completed.');
    } finally {
      elements.submitButton.disabled = false;
      elements.submitLabel.textContent = registering ? 'Create account' : 'Sign in';
    }
  }

  elements.modeButtons.forEach((button) => button.addEventListener('click', () => setMode(button.dataset.mode)));
  elements.form.addEventListener('submit', submitAuth);
  elements.refreshTickets.addEventListener('click', () => {
    const session = getStoredSession();
    if (session.token) loadTickets(session);
  });
  elements.logoutButton.addEventListener('click', () => {
    clearSession();
    showAuth();
    setMode('login');
    elements.form.reset();
    elements.tenantId.value = DEFAULT_TENANT;
  });
  elements.platformAccess.addEventListener('click', () => {
    setMode('login');
    elements.tenantId.value = PLATFORM_TENANT;
    elements.email.value = 'superadmin@pqrs.local';
    elements.password.value = '';
    setFeedback('Platform administrator access selected.');
  });

  const storedSession = getStoredSession();
  if (storedSession.token && storedSession.user && storedSession.tenantId) {
    window.location.replace(storedSession.user.role === 'SuperAdmin' ? '/platform/index.html' : '/dashboard/index.html');
  } else {
    setMode('login');
  }
})();
