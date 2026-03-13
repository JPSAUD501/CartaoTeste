const state = {
  activeTraceId: null,
  summary: null,
  cards: [],
  events: [],
  timelineEvents: [],
  connection: null
};

const form = document.getElementById("card-form");
const submitButton = document.getElementById("submit-button");
const hubStatus = document.getElementById("hub-status");
const activeTrace = document.getElementById("active-trace");
const cardsList = document.getElementById("cards-list");
const eventsList = document.getElementById("events-list");
const timelineEmpty = document.getElementById("timeline-empty");

const metrics = {
  cards: document.getElementById("metric-cards"),
  success: document.getElementById("metric-success"),
  rejected: document.getElementById("metric-rejected"),
  consumed: document.getElementById("metric-consumed")
};

const responseFields = {
  status: document.getElementById("response-status"),
  latency: document.getElementById("response-latency"),
  brand: document.getElementById("response-brand"),
  card: document.getElementById("response-card"),
  message: document.getElementById("response-message"),
  trace: document.getElementById("response-trace")
};

initialize().catch((error) => {
  console.error(error);
  setHubStatus("Falha ao carregar", "pill-error");
});

async function initialize() {
  bindPresets();
  bindForm();
  await loadInitialData();
  await connectHub();
}

function bindPresets() {
  document.querySelectorAll(".preset").forEach((button) => {
    button.addEventListener("click", () => {
      document.getElementById("card-number").value = button.dataset.cardNumber ?? "";
      document.getElementById("cardholder-name").value = button.dataset.cardholderName ?? "";
      document.getElementById("birth-date").value = button.dataset.birthDate ?? "";
      document.getElementById("card-number").focus();
    });
  });
}

function bindForm() {
  form.addEventListener("submit", async (event) => {
    event.preventDefault();

    const payload = {
      cardNumber: document.getElementById("card-number").value.trim(),
      cardholderName: document.getElementById("cardholder-name").value.trim(),
      birthDate: document.getElementById("birth-date").value
    };

    submitButton.disabled = true;
    responseFields.status.textContent = "Enviando";
    responseFields.message.textContent = "Processando a solicitacao e aguardando o trace da API.";
    responseFields.brand.textContent = "--";
    responseFields.card.textContent = "--";
    responseFields.trace.textContent = "--";

    const startedAt = performance.now();

    try {
      const response = await fetch("/api/cards", {
        method: "POST",
        headers: {
          "Content-Type": "application/json"
        },
        body: JSON.stringify(payload)
      });

      const duration = Math.round(performance.now() - startedAt);
      const responseBody = await readJsonSafely(response);
      const traceId = response.headers.get("X-Trace-Id");

      state.activeTraceId = traceId;
      responseFields.status.textContent = `${response.status}`;
      responseFields.latency.textContent = `${duration} ms`;
      responseFields.trace.textContent = traceId ?? "--";
      activeTrace.textContent = traceId ?? "Trace nao informado";

      if (response.ok) {
        responseFields.brand.textContent = responseBody.brand ?? "--";
        responseFields.card.textContent = responseBody.maskedCardNumber ?? "--";
        responseFields.message.textContent = "Cartao validado, persistido e pronto para acompanhar na timeline.";
      } else {
        responseFields.brand.textContent = "--";
        responseFields.card.textContent = "--";
        responseFields.message.textContent = responseBody?.detail ?? "A API recusou a operacao.";
      }

      await refreshData();
      renderTimeline();
    } catch (error) {
      console.error(error);
      responseFields.status.textContent = "Falha";
      responseFields.message.textContent = "Nao foi possivel falar com a API neste momento.";
    } finally {
      submitButton.disabled = false;
    }
  });
}

async function loadInitialData() {
  await refreshData();

  if (!state.activeTraceId && state.events.length > 0) {
    state.activeTraceId = state.events[0].traceId;
    activeTrace.textContent = state.activeTraceId;
  }

  renderAll();
}

async function refreshData() {
  const [summary, cards, events] = await Promise.all([
    fetchJson("/api/dashboard/summary"),
    fetchJson("/api/dashboard/cards?take=6"),
    fetchJson("/api/dashboard/events?take=18")
  ]);

  state.summary = summary;
  state.cards = cards;
  state.events = events;
  state.timelineEvents = pickTimelineEvents(events, state.activeTraceId);
  renderAll();
}

async function connectHub() {
  if (!window.signalR) {
    setHubStatus("SignalR indisponivel", "pill-error");
    return;
  }

  const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/monitoring")
    .withAutomaticReconnect()
    .build();

  connection.on("monitoring-event", (monitoringEvent) => {
    state.events = [monitoringEvent, ...state.events].slice(0, 24);

    if (!state.activeTraceId) {
      state.activeTraceId = monitoringEvent.traceId;
      activeTrace.textContent = state.activeTraceId;
    }

    if (monitoringEvent.traceId === state.activeTraceId) {
      state.timelineEvents = pickTimelineEvents(state.events, state.activeTraceId);
      renderTimeline();
    }

    renderEvents();
  });

  connection.on("summary-updated", (summary) => {
    state.summary = summary;
    renderSummary();
    refreshCards().catch(console.error);
  });

  connection.onreconnecting(() => setHubStatus("Reconectando", "pill-warning"));
  connection.onreconnected(() => setHubStatus("Ao vivo", "pill-live"));
  connection.onclose(() => setHubStatus("Desconectado", "pill-error"));

  try {
    await connection.start();
    state.connection = connection;
    setHubStatus("Ao vivo", "pill-live");
  } catch (error) {
    console.error(error);
    setHubStatus("Falha no hub", "pill-error");
  }
}

async function refreshCards() {
  state.cards = await fetchJson("/api/dashboard/cards?take=6");
  renderCards();
}

function renderAll() {
  renderSummary();
  renderCards();
  renderEvents();
  renderTimeline();
}

function renderSummary() {
  if (!state.summary) {
    return;
  }

  metrics.cards.textContent = String(state.summary.registeredCards);
  metrics.success.textContent = String(state.summary.successfulRegistrations);
  metrics.rejected.textContent = String(state.summary.rejectedRequests);
  metrics.consumed.textContent = String(state.summary.consumedEvents);
}

function renderCards() {
  if (!state.cards || state.cards.length === 0) {
    cardsList.innerHTML = `<p class="empty-note">Nenhum cartao persistido ainda. Rode uma validacao valida para ver a trilha completa.</p>`;
    return;
  }

  cardsList.innerHTML = state.cards.map((card) => `
    <article class="stack-item">
      <strong>${escapeHtml(card.maskedCardNumber)}</strong>
      <div class="stack-meta">
        <span class="pill pill-success">${escapeHtml(card.brand)}</span>
        <span>${escapeHtml(card.cardholderName)}</span>
        <span>${formatDateTime(card.createdAtUtc)}</span>
      </div>
    </article>
  `).join("");
}

function renderEvents() {
  if (!state.events || state.events.length === 0) {
    eventsList.innerHTML = `<p class="empty-note">Nenhum evento operacional registrado ainda.</p>`;
    return;
  }

  eventsList.innerHTML = state.events.slice(0, 12).map((monitoringEvent) => `
    <article class="stack-item">
      <div class="stack-meta">
        <span class="pill ${severityClass(monitoringEvent.severity)}">${labelForStage(monitoringEvent.stage)}</span>
        <span>${escapeHtml(monitoringEvent.source)}</span>
        <span>${formatDateTime(monitoringEvent.occurredAtUtc)}</span>
      </div>
      <strong>${escapeHtml(monitoringEvent.message)}</strong>
      <div class="stack-meta">
        <span>Trace ${escapeHtml(shortTrace(monitoringEvent.traceId))}</span>
        ${monitoringEvent.maskedCardNumber ? `<span>${escapeHtml(monitoringEvent.maskedCardNumber)}</span>` : ""}
        ${monitoringEvent.brand ? `<span>${escapeHtml(monitoringEvent.brand)}</span>` : ""}
      </div>
    </article>
  `).join("");
}

function renderTimeline() {
  const items = Array.from(document.querySelectorAll(".timeline li"));
  items.forEach((item) => {
    item.classList.remove("is-active", "is-complete", "is-failed");
  });

  if (!state.activeTraceId || state.timelineEvents.length === 0) {
    timelineEmpty.hidden = false;
    return;
  }

  timelineEmpty.hidden = true;
  activeTrace.textContent = state.activeTraceId;
  const stages = state.timelineEvents.map((eventItem) => eventItem.stage);
  const latestStage = state.timelineEvents[0]?.stage;

  items.forEach((item) => {
    const stage = item.dataset.stage;
    if (!stage) {
      return;
    }

    if (stages.includes(stage)) {
      item.classList.add(isFailureStage(stage) ? "is-failed" : "is-complete");
    }

    if (stage === latestStage) {
      item.classList.add(isFailureStage(stage) ? "is-failed" : "is-active");
    }
  });
}

function setHubStatus(text, pillClass) {
  hubStatus.textContent = text;
  hubStatus.className = `pill ${pillClass}`;
}

function pickTimelineEvents(events, traceId) {
  if (!traceId) {
    return [];
  }

  return events
    .filter((monitoringEvent) => monitoringEvent.traceId === traceId)
    .sort((left, right) => right.id - left.id);
}

function severityClass(severity) {
  switch (severity) {
    case "info":
      return "pill-live";
    case "warning":
      return "pill-warning";
    case "error":
      return "pill-error";
    default:
      return "pill-neutral";
  }
}

function labelForStage(stage) {
  switch (stage) {
    case "request-received":
      return "Request recebida";
    case "payload-rejected":
      return "Payload invalido";
    case "business-rejected":
      return "Cartao recusado";
    case "card-persisted":
      return "Persistido";
    case "event-published":
      return "Evento publicado";
    case "event-consumed":
      return "Evento consumido";
    default:
      return stage;
  }
}

function isFailureStage(stage) {
  return stage === "payload-rejected" || stage === "business-rejected";
}

async function fetchJson(url) {
  const response = await fetch(url);
  if (!response.ok) {
    throw new Error(`Falha ao carregar ${url}`);
  }

  return response.json();
}

async function readJsonSafely(response) {
  const text = await response.text();
  if (!text) {
    return {};
  }

  try {
    return JSON.parse(text);
  } catch {
    return {};
  }
}

function formatDateTime(value) {
  return new Intl.DateTimeFormat("pt-BR", {
    dateStyle: "short",
    timeStyle: "medium",
    timeZone: "UTC"
  }).format(new Date(value));
}

function shortTrace(traceId) {
  return traceId.length > 12 ? `${traceId.slice(0, 12)}...` : traceId;
}

function escapeHtml(value) {
  return String(value)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#39;");
}
