import { MockShareholderApi } from "./api/shareholder-api.js";
import { ObjectPool } from "./core/object-pool.js";
import { ShardedStore } from "./core/sharded-store.js";

const api = new MockShareholderApi();

const store = new ShardedStore({
  ui: {
    searchText: "",
    selectedGroup: "ALL",
    selectedId: "",
  },
  data: {
    metrics: [],
    shareholders: [],
  },
});

const metricHost = document.querySelector("#metrics");
const rowHost = document.querySelector("#shareholderRows");
const detailName = document.querySelector("#detailName");
const detailBadge = document.querySelector("#detailBadge");
const detailCard = document.querySelector("#detailCard");
const activityList = document.querySelector("#activityList");
const searchInput = document.querySelector("#searchInput");
const groupFilter = document.querySelector("#groupFilter");

const rowPool = new ObjectPool(() => {
  const row = document.createElement("button");
  row.type = "button";
  row.className = "table__row";
  row.innerHTML = `
    <span class="row-code"></span>
    <span class="row-person"></span>
    <span class="row-group"></span>
    <span class="row-shares"></span>
    <span class="row-percent"></span>
    <span class="row-status"></span>
  `;
  return row;
});

const groupMap = {
  FOUNDING: "Sang lap",
  STRATEGIC: "Chien luoc",
  INTERNAL: "Noi bo",
};

const statusMap = {
  ACTIVE: {
    label: "Hoat dong",
    cssClass: "status status--active",
    badge: "DONG BO",
  },
  WAITING_SYNC: {
    label: "Cho dong bo",
    cssClass: "status status--waiting",
    badge: "CHO DONG BO",
  },
};

function filterShareholders(shareholders, searchText, selectedGroup) {
  const normalized = searchText.trim().toLowerCase();

  return shareholders.filter((item) => {
    const matchesGroup = selectedGroup === "ALL" || item.group === selectedGroup;
    if (!matchesGroup) {
      return false;
    }

    if (!normalized) {
      return true;
    }

    const token = `${item.code} ${item.name} ${item.identityNo}`.toLowerCase();
    return token.includes(normalized);
  });
}

function renderMetrics(metrics) {
  metricHost.textContent = "";

  for (let index = 0; index < metrics.length; index += 1) {
    const item = metrics[index];
    const card = document.createElement("article");
    card.className = "metric";
    card.innerHTML = `
      <p class="eyebrow">${item.label}</p>
      <p class="metric__value">${item.value}</p>
      <p class="metric__note">${item.note}</p>
    `;
    metricHost.appendChild(card);
  }
}

function renderRows(items, selectedId) {
  rowPool.releaseAll();
  rowHost.textContent = "";

  const fragment = document.createDocumentFragment();

  for (let index = 0; index < items.length; index += 1) {
    const shareholder = items[index];
    const row = rowPool.acquire();
    const status = statusMap[shareholder.status];

    row.classList.toggle("table__row--active", shareholder.id === selectedId);
    row.querySelector(".row-code").textContent = shareholder.code;
    row.querySelector(".row-person").innerHTML = `<span class="row-title">${shareholder.name}</span><span class="row-subtitle">${shareholder.identityNo}</span>`;
    row.querySelector(".row-group").textContent = groupMap[shareholder.group];
    row.querySelector(".row-shares").textContent = shareholder.shares.toLocaleString("vi-VN");
    row.querySelector(".row-percent").textContent = `${shareholder.ownershipPercent}%`;
    row.querySelector(".row-status").innerHTML = `<span class="${status.cssClass}">${status.label}</span>`;
    row.onclick = () => {
      store.patch("ui", { selectedId: shareholder.id });
    };

    fragment.appendChild(row);
  }

  rowHost.appendChild(fragment);
}

function renderDetail(shareholder) {
  if (!shareholder) {
    detailName.textContent = "Khong tim thay du lieu";
    detailBadge.textContent = "TRONG";
    detailCard.textContent = "";
    activityList.textContent = "";
    return;
  }

  const status = statusMap[shareholder.status];
  detailName.textContent = shareholder.name;
  detailBadge.textContent = status.badge;
  detailCard.innerHTML = `
    <div class="detail-grid">
      <div class="detail-item"><span class="eyebrow">Ma co dong</span><strong>${shareholder.code}</strong></div>
      <div class="detail-item"><span class="eyebrow">Nhom so huu</span><strong>${groupMap[shareholder.group]}</strong></div>
      <div class="detail-item"><span class="eyebrow">Tong co phan</span><strong>${shareholder.shares.toLocaleString("vi-VN")}</strong></div>
      <div class="detail-item"><span class="eyebrow">Ti le bieu quyet</span><strong>${shareholder.votingPercent}%</strong></div>
      <div class="detail-item"><span class="eyebrow">Danh muc uoc tinh</span><strong>${shareholder.portfolioValue}</strong></div>
      <div class="detail-item"><span class="eyebrow">Cap nhat gan nhat</span><strong>${shareholder.updatedAt}</strong></div>
    </div>
    <div class="detail-grid">
      <div class="detail-item"><span class="eyebrow">Lien he</span><strong>${shareholder.phone}</strong></div>
      <div class="detail-item"><span class="eyebrow">Email</span><strong>${shareholder.email}</strong></div>
      <div class="detail-item"><span class="eyebrow">Dia chi</span><strong>${shareholder.address}</strong></div>
      <div class="detail-item"><span class="eyebrow">Trang thai</span><strong>${status.label}</strong></div>
    </div>
  `;

  activityList.textContent = "";
  for (let index = 0; index < shareholder.activities.length; index += 1) {
    const activity = shareholder.activities[index];
    const node = document.createElement("article");
    node.className = "activity";
    node.innerHTML = `<strong>${activity.title}</strong><p>${activity.description}</p><p>${activity.at}</p>`;
    activityList.appendChild(node);
  }
}

function syncView(state) {
  const filtered = filterShareholders(
    state.data.shareholders,
    state.ui.searchText,
    state.ui.selectedGroup,
  );

  const selected =
    filtered.find((item) => item.id === state.ui.selectedId) ||
    filtered[0] ||
    state.data.shareholders[0];

  renderMetrics(state.data.metrics);
  renderRows(filtered, selected?.id || "");
  renderDetail(selected);

  if (selected && selected.id !== state.ui.selectedId) {
    store.patch("ui", { selectedId: selected.id });
  }
}

searchInput.addEventListener("input", (event) => {
  store.patch("ui", { searchText: event.target.value });
});

groupFilter.addEventListener("change", (event) => {
  store.patch("ui", { selectedGroup: event.target.value });
});

store.subscribe(syncView);

async function bootstrap() {
  const dashboard = await api.fetchDashboard();
  store.patch("data", dashboard);
}

bootstrap();
