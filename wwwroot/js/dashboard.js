/* ═══════════════════════════════════════════════════════════
   Workout Calendar – Dashboard
   Fetches /Dashboard/ChartData and renders all widgets.
   ═══════════════════════════════════════════════════════════ */

(function () {
    "use strict";

    // ── Type metadata (emoji + label + colour) ──
    const TYPE_META = {
        Running:  { emoji: "🏃", label: "Running",  color: "#28a745" },
        Cycling:  { emoji: "🚴", label: "Cycling",  color: "#007bff" },
        Swimming: { emoji: "🏊", label: "Swimming", color: "#17a2b8" },
        Gym:      { emoji: "🏋️", label: "Gym",      color: "#dc3545" },
        Yoga:     { emoji: "🧘", label: "Yoga",     color: "#6f42c1" },
        HIIT:     { emoji: "⚡", label: "HIIT",     color: "#fd7e14" },
        Other:    { emoji: "📋", label: "Other",    color: "#6c757d" }
    };

    const MONTH_NAMES = [
        "January","February","March","April","May","June",
        "July","August","September","October","November","December"
    ];

    // ── Chart instances (so we can destroy & re-create) ──
    let chartDailyCalories = null;
    let chartTypeBreakdown = null;
    let chartMonthlyTrend  = null;

    // ── DOM refs ──
    const $year   = document.getElementById("dashYear");
    const $month  = document.getElementById("dashMonth");
    const $streak = document.getElementById("streakBadge");
    const $streakText = document.getElementById("streakText");

    // ═══════════════════════════════════════════
    //  Populate year / month selectors
    // ═══════════════════════════════════════════
    function initSelectors() {
        const now = new Date();
        const currentYear = now.getFullYear();
        const currentMonth = now.getMonth() + 1; // 1-based

        // Years: current-3 … current+1
        for (let y = currentYear - 3; y <= currentYear + 1; y++) {
            const opt = document.createElement("option");
            opt.value = y;
            opt.textContent = y;
            if (y === currentYear) opt.selected = true;
            $year.appendChild(opt);
        }

        // Months
        for (let m = 1; m <= 12; m++) {
            const opt = document.createElement("option");
            opt.value = m;
            opt.textContent = MONTH_NAMES[m - 1];
            if (m === currentMonth) opt.selected = true;
            $month.appendChild(opt);
        }

        $year.addEventListener("change", loadData);
        $month.addEventListener("change", loadData);
    }

    // ═══════════════════════════════════════════
    //  Fetch data
    // ═══════════════════════════════════════════
    async function loadData() {
        const year  = parseInt($year.value, 10);
        const month = parseInt($month.value, 10);
        const url = `/Dashboard/ChartData?year=${year}&month=${month}`;

        try {
            const res = await fetch(url, { credentials: "same-origin" });
            if (!res.ok) throw new Error(`HTTP ${res.status}`);
            const data = await res.json();
            renderAll(data);
        } catch (err) {
            console.error("Dashboard load failed:", err);
            showLoadingError();
        }
    }

    function showLoadingError() {
        document.getElementById("recentWorkoutsBody").innerHTML =
            '<tr><td colspan="5" class="text-center text-danger py-3">Failed to load data.</td></tr>';
        document.getElementById("achievementsContainer").innerHTML =
            '<div class="text-center text-danger py-3">Failed to load.</div>';
    }

    // ═══════════════════════════════════════════
    //  Render everything
    // ═══════════════════════════════════════════
    function renderAll(data) {
        renderSummary(data.summary);
        renderStreak(data.streak);
        renderDailyCaloriesChart(data.dailyStats);
        renderTypeBreakdownChart(data.typeBreakdown);
        renderMonthlyTrendChart(data.monthlyTrend);
        renderRecentWorkouts(data.recentWorkouts);
        renderAchievements(data.achievements);
        renderRecommendations(data.recommendations);
        loadAndRenderWeightDynamics();
        loadAndRenderDimensions();
    }
    
    async function loadAndRenderWeightDynamics() {
        try {
            const res = await fetch('/BodyWeight/ChartData');
            if (!res.ok) return;
            const data = await res.json();
            renderWeightDynamicsChart(data);
        } catch (e) {
            console.error('Failed to load weight dynamics for dashboard', e);
        }
    }

    // ── Summary cards ──
    function renderSummary(s) {
        document.getElementById("sumWorkouts").textContent  = s.totalWorkouts;
        document.getElementById("sumDistance").textContent   = s.totalDistanceKm.toFixed(1);
        document.getElementById("sumCaloriesBurned").textContent   = s.totalCaloriesBurned.toLocaleString();
        document.getElementById("sumCaloriesGained").textContent   = s.totalCaloriesGained.toLocaleString();
        const netStr = s.netCalories > 0 ? "+" + s.netCalories : s.netCalories.toString();
        document.getElementById("sumNetCalories").textContent   = netStr;
        document.getElementById("sumWeight").textContent   = s.currentWeightKg != null ? s.currentWeightKg.toFixed(1) : "–";
    }

    // ── Streak badge ──
    function renderStreak(streak) {
        if (streak && streak.currentStreak > 0) {
            $streak.classList.remove("d-none");
            $streakText.textContent =
                `${streak.currentStreak}-day streak!` +
                (streak.longestStreak > streak.currentStreak
                    ? `  (Longest: ${streak.longestStreak} days)`
                    : "");
        } else {
            $streak.classList.add("d-none");
        }
    }

    let chartWeightDynamics = null;
    function renderWeightDynamicsChart(data) {
        const ctx = document.getElementById("chartWeightDynamics")?.getContext("2d");
        if (!ctx) return;
        if (chartWeightDynamics) chartWeightDynamics.destroy();
        
        if (!data || data.length === 0) {
            // Show placeholder
            chartWeightDynamics = new Chart(ctx, {
                type: "line",
                data: { labels: ["No data"], datasets: [{ data: [] }] },
                options: { responsive: true, maintainAspectRatio: false }
            });
            return;
        }

        chartWeightDynamics = new Chart(ctx, {
            type: 'line',
            data: {
                labels: data.map(d => d.date),
                datasets: [{
                    label: 'Weight (kg)',
                    data: data.map(d => d.weight),
                    borderColor: '#6c757d',
                    backgroundColor: 'rgba(108, 117, 125, 0.15)',
                    fill: true,
                    tension: 0.3,
                    pointRadius: 3,
                    pointHoverRadius: 6
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        callbacks: {
                            label: item => `${item.parsed.y} kg`
                        }
                    }
                },
                scales: {
                    x: { title: { display: true, text: 'Date' } },
                    y: { 
                        title: { display: true, text: 'Weight (kg)' },
                        min: Math.floor(Math.min(...data.map(d => d.weight)) - 2),
                        max: Math.ceil(Math.max(...data.map(d => d.weight)) + 2)
                    }
                }
            }
        });
    }

    async function loadAndRenderDimensions() {
        try {
            const res = await fetch('/BodyDimension/ChartData');
            if (!res.ok) return;
            const data = await res.json();
            renderBodyDimensionsChart(data);
        } catch (e) {
            console.error('Failed to load dimensions for dashboard', e);
        }
    }

    let chartBodyDimensions = null;
    function renderBodyDimensionsChart(data) {
        const ctx = document.getElementById("chartBodyDimensions")?.getContext("2d");
        if (!ctx) return;
        if (chartBodyDimensions) chartBodyDimensions.destroy();
        
        if (!data || data.length === 0) {
            // Show placeholder
            chartBodyDimensions = new Chart(ctx, {
                type: "line",
                data: { labels: ["No data"], datasets: [{ data: [] }] },
                options: { responsive: true, maintainAspectRatio: false }
            });
            return;
        }

        chartBodyDimensions = new Chart(ctx, {
            type: 'line',
            data: {
                labels: data.map(d => d.date),
                datasets: [
                    {
                        label: 'Chest (cm)',
                        data: data.map(d => d.chest),
                        borderColor: '#3b82f6',
                        backgroundColor: 'rgba(59, 130, 246, 0.1)',
                        tension: 0.3, pointRadius: 3, pointHoverRadius: 6,
                        spanGaps: true
                    },
                    {
                        label: 'Waist (cm)',
                        data: data.map(d => d.waist),
                        borderColor: '#10b981',
                        backgroundColor: 'rgba(16, 185, 129, 0.1)',
                        tension: 0.3, pointRadius: 3, pointHoverRadius: 6,
                        spanGaps: true
                    },
                    {
                        label: 'Hips (cm)',
                        data: data.map(d => d.hips),
                        borderColor: '#0ea5e9',
                        backgroundColor: 'rgba(14, 165, 233, 0.1)',
                        tension: 0.3, pointRadius: 3, pointHoverRadius: 6,
                        spanGaps: true
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: {
                    mode: 'index',
                    intersect: false,
                },
                plugins: {
                    legend: { position: 'bottom' },
                    tooltip: {
                        callbacks: { label: item => `${item.dataset.label}: ${item.parsed.y} cm` }
                    }
                },
                scales: {
                    x: { title: { display: true, text: 'Date' } },
                    y: { title: { display: true, text: 'Centimeters (cm)' } }
                }
            }
        });
    }

    // ── Daily calories line chart ──
    function renderDailyCaloriesChart(dailyStats) {
        const ctx = document.getElementById("chartDailyCalories").getContext("2d");
        if (chartDailyCalories) chartDailyCalories.destroy();

        const labels = dailyStats.map(d => d.day);
        const burnedValues = dailyStats.map(d => d.caloriesBurned);
        const gainedValues = dailyStats.map(d => d.caloriesGained);

        chartDailyCalories = new Chart(ctx, {
            type: "line",
            data: {
                labels,
                datasets: [
                    {
                        label: "Burned",
                        data: burnedValues,
                        borderColor: "#dc3545",
                        backgroundColor: "rgba(220,53,69,0.12)",
                        fill: true,
                        tension: 0.3,
                        pointRadius: 3,
                        pointHoverRadius: 6
                    },
                    {
                        label: "Gained",
                        data: gainedValues,
                        borderColor: "#ffc107",
                        backgroundColor: "rgba(255,193,7,0.12)",
                        fill: true,
                        tension: 0.3,
                        pointRadius: 3,
                        pointHoverRadius: 6
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        callbacks: {
                            title: items => `Day ${items[0].label}`,
                            label: item => `${item.parsed.y} kcal`
                        }
                    }
                },
                scales: {
                    x: { title: { display: true, text: "Day" } },
                    y: { beginAtZero: true, title: { display: true, text: "Calories (kcal)" } }
                }
            }
        });
    }

    // ── Type breakdown doughnut ──
    function renderTypeBreakdownChart(typeBreakdown) {
        const ctx = document.getElementById("chartTypeBreakdown").getContext("2d");
        if (chartTypeBreakdown) chartTypeBreakdown.destroy();

        const filtered = typeBreakdown.filter(t => t.count > 0);
        const labels = filtered.map(t => {
            const meta = TYPE_META[t.type] || { emoji: "📋", label: t.type };
            return `${meta.emoji} ${meta.label}`;
        });
        const values = filtered.map(t => t.count);
        const colors = filtered.map(t => (TYPE_META[t.type] || { color: "#6c757d" }).color);

        if (filtered.length === 0) {
            // Show a placeholder message
            chartTypeBreakdown = new Chart(ctx, {
                type: "doughnut",
                data: {
                    labels: ["No workouts"],
                    datasets: [{ data: [1], backgroundColor: ["#e9ecef"], borderWidth: 0 }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: { legend: { display: false }, tooltip: { enabled: false } }
                }
            });
            return;
        }

        chartTypeBreakdown = new Chart(ctx, {
            type: "doughnut",
            data: {
                labels,
                datasets: [{
                    data: values,
                    backgroundColor: colors,
                    borderWidth: 2,
                    borderColor: "#fff"
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                cutout: "55%",
                plugins: {
                    legend: { position: "bottom", labels: { padding: 16, usePointStyle: true } },
                    tooltip: {
                        callbacks: {
                            label: item => ` ${item.label}: ${item.parsed} workout(s)`
                        }
                    }
                }
            }
        });
    }

    // ── 12-month trend line chart ──
    function renderMonthlyTrendChart(trend) {
        const ctx = document.getElementById("chartMonthlyTrend").getContext("2d");
        if (chartMonthlyTrend) chartMonthlyTrend.destroy();

        const labels = trend.map(t => MONTH_NAMES[t.month - 1]);
        const values = trend.map(t => t.distanceKm);

        chartMonthlyTrend = new Chart(ctx, {
            type: "line",
            data: {
                labels,
                datasets: [{
                    label: "Distance (km)",
                    data: values,
                    borderColor: "#28a745",
                    backgroundColor: "rgba(40,167,69,0.12)",
                    fill: true,
                    tension: 0.35,
                    pointRadius: 4,
                    pointHoverRadius: 7
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        callbacks: {
                            label: item => `${item.parsed.y} km`
                        }
                    }
                },
                scales: {
                    x: { title: { display: true, text: "Month" } },
                    y: { beginAtZero: true, title: { display: true, text: "Distance (km)" } }
                }
            }
        });
    }

    // ── Recent workouts table ──
    function renderRecentWorkouts(workouts) {
        const tbody = document.getElementById("recentWorkoutsBody");
        if (!workouts || workouts.length === 0) {
            tbody.innerHTML = '<tr><td colspan="5" class="text-center text-muted py-3">No workouts yet.</td></tr>';
            return;
        }

        tbody.innerHTML = workouts.map(w => {
            const meta = TYPE_META[w.workoutType] || { emoji: "📋", label: w.workoutType };
            const dateStr = new Date(w.workoutDate).toLocaleDateString("en-US", {
                year: "numeric", month: "short", day: "numeric"
            });
            const dist = w.distanceKm != null ? `${w.distanceKm.toFixed(1)} km` : "–";
            const cal  = w.caloriesBurned != null ? `${w.caloriesBurned.toLocaleString()} kcal` : "–";
            const dur  = w.durationMinutes != null ? `${w.durationMinutes} min` : "–";

            return `<tr>
                <td>${dateStr}</td>
                <td>${meta.emoji} ${meta.label}</td>
                <td>${dist}</td>
                <td>${cal}</td>
                <td>${dur}</td>
            </tr>`;
        }).join("");
    }

    // ── Achievements ──
    function renderAchievements(achievements) {
        const container = document.getElementById("achievementsContainer");
        if (!achievements || achievements.length === 0) {
            container.innerHTML = '<div class="text-center text-muted py-3">No achievements yet.</div>';
            return;
        }

        container.innerHTML = achievements.map(a => {
            const cls = a.unlocked ? "achievement-unlocked" : "achievement-locked";
            return `<div class="d-flex align-items-center gap-3 py-2 ${cls}">
                <span class="fs-3">${a.icon}</span>
                <div>
                    <div class="fw-semibold">${a.title}</div>
                    <div class="small text-muted">${a.description}</div>
                </div>
                <span class="ms-auto">${a.unlocked ? "✅" : "🔒"}</span>
            </div>`;
        }).join("");
    }

    // ── Recommendations ──
    function renderRecommendations(recs) {
        const container = document.getElementById("recommendationsContainer");
        if (!recs || recs.length === 0) {
            container.innerHTML = '<div class="text-center text-muted py-3">No recommendations right now.</div>';
            return;
        }

        container.innerHTML = recs.map(r => {
            let icon = "💡";
            let colorCls = "text-info";
            if (r.type === "success") { icon = "✅"; colorCls = "text-success"; }
            else if (r.type === "warning") { icon = "⚠️"; colorCls = "text-warning"; }
            
            return `<div class="d-flex align-items-start gap-3 py-2 border-bottom">
                <span class="fs-4">${icon}</span>
                <div class="${colorCls} fw-medium align-self-center mb-0" style="font-size: 0.95rem;">
                    ${r.message}
                </div>
            </div>`;
        }).join("");
    }

    // ═══════════════════════════════════════════
    //  Init
    // ═══════════════════════════════════════════
    document.addEventListener("DOMContentLoaded", () => {
        initSelectors();
        loadData();
    });
})();
