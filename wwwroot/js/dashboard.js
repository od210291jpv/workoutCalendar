/* ═══════════════════════════════════════════════════════════
   Workout Calendar – Dashboard
   Fetches /Dashboard/ChartData and renders all widgets.
   ═══════════════════════════════════════════════════════════ */

(function () {
    "use strict";

    // ── Type metadata (emoji + label + colour) ──
    const TYPE_META = {
        Running:  { emoji: "🏃", label: "Running",  color: "#10b981" },   // emerald
        Cycling:  { emoji: "🚴", label: "Cycling",  color: "#6366f1" },   // indigo
        Swimming: { emoji: "🏊", label: "Swimming", color: "#0ea5e9" },   // sky
        Gym:      { emoji: "🏋️", label: "Gym",      color: "#f43f5e" },   // rose
        Yoga:     { emoji: "🧘", label: "Yoga",     color: "#a855f7" },   // violet
        HIIT:     { emoji: "⚡", label: "HIIT",     color: "#f97316" },   // orange
        Other:    { emoji: "📋", label: "Other",    color: "#94a3b8" }    // slate
    };

    // ── Detect dark mode ──
    function isDark() {
        return document.documentElement.getAttribute("data-bs-theme") === "dark";
    }

    // ── Shared modern chart defaults ──
    function baseScales(xLabel, yLabel) {
        const dark = isDark();
        const gridColor  = dark ? "rgba(255,255,255,0.06)" : "rgba(99,102,241,0.08)";
        const tickColor  = dark ? "#64748b" : "#94a3b8";
        const titleColor = dark ? "#94a3b8" : "#64748b";
        return {
            x: {
                grid:  { color: gridColor, drawBorder: false },
                ticks: { color: tickColor, font: { size: 11, family: "Inter, system-ui, sans-serif" } },
                ...(xLabel ? { title: { display: true, text: xLabel, color: titleColor, font: { size: 11 } } } : {})
            },
            y: {
                beginAtZero: true,
                grid:  { color: gridColor, drawBorder: false },
                ticks: { color: tickColor, font: { size: 11, family: "Inter, system-ui, sans-serif" } },
                ...(yLabel ? { title: { display: true, text: yLabel, color: titleColor, font: { size: 11 } } } : {})
            }
        };
    }

    function baseTooltip() {
        const dark = isDark();
        return {
            backgroundColor: dark ? "rgba(15,23,42,0.92)" : "rgba(255,255,255,0.95)",
            titleColor:  dark ? "#e2e8f0" : "#1e293b",
            bodyColor:   dark ? "#94a3b8" : "#475569",
            borderColor: dark ? "rgba(255,255,255,0.08)" : "rgba(99,102,241,0.15)",
            borderWidth: 1,
            padding: 10,
            cornerRadius: 10,
            titleFont:  { size: 12, weight: "600", family: "Inter, system-ui, sans-serif" },
            bodyFont:   { size: 12, family: "Inter, system-ui, sans-serif" },
            displayColors: true,
            boxPadding: 4
        };
    }

    function baseLegend() {
        const dark = isDark();
        return {
            position: "bottom",
            labels: {
                padding: 18,
                usePointStyle: true,
                boxWidth: 12,
                boxHeight: 12,
                color: dark ? "#94a3b8" : "#64748b",
                font: { size: 12, family: "Inter, system-ui, sans-serif" }
            }
        };
    }

    // Create a vertical gradient fill for a canvas dataset
    function makeGradient(ctx, colorTop, colorBot, height) {
        const h = height || 220;
        const g = ctx.createLinearGradient(0, 0, 0, h);
        g.addColorStop(0,   colorTop);
        g.addColorStop(1,   colorBot);
        return g;
    }

    const MONTH_NAMES = [
        "Январь","Февраль","Март","Апрель","Май","Июнь",
        "Июль","Август","Сентябрь","Октябрь","Ноябрь","Декабрь"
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
            chartWeightDynamics = new Chart(ctx, {
                type: "line",
                data: { labels: ["Нет данных"], datasets: [{ data: [] }] },
                options: { responsive: true, maintainAspectRatio: false }
            });
            return;
        }

        const gradient = makeGradient(ctx, "rgba(100,116,139,0.35)", "rgba(100,116,139,0.0)", 220);
        const scales   = baseScales(null, "кг");
        scales.y.min   = Math.floor(Math.min(...data.map(d => d.weight)) - 2);
        scales.y.max   = Math.ceil(Math.max(...data.map(d => d.weight)) + 2);
        scales.y.beginAtZero = false;

        chartWeightDynamics = new Chart(ctx, {
            type: "line",
            data: {
                labels: data.map(d => d.date),
                datasets: [{
                    label: "Вес (кг)",
                    data: data.map(d => d.weight),
                    borderColor: "#64748b",
                    borderWidth: 2,
                    backgroundColor: gradient,
                    fill: true,
                    tension: 0.4,
                    pointRadius: 4,
                    pointBackgroundColor: "#64748b",
                    pointHoverRadius: 7,
                    pointHoverBackgroundColor: "#fff",
                    pointHoverBorderColor: "#64748b",
                    pointHoverBorderWidth: 2
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: "index", intersect: false },
                plugins: {
                    legend: { display: false },
                    tooltip: { ...baseTooltip(), callbacks: { label: item => ` ${item.parsed.y} кг` } }
                },
                scales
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
            chartBodyDimensions = new Chart(ctx, {
                type: "line",
                data: { labels: ["Нет данных"], datasets: [{ data: [] }] },
                options: { responsive: true, maintainAspectRatio: false }
            });
            return;
        }

        const makeDs = (label, values, color) => ({
            label,
            data: values,
            borderColor: color,
            backgroundColor: "transparent",
            borderWidth: 2.5,
            tension: 0.4,
            pointRadius: 4,
            pointBackgroundColor: color,
            pointHoverRadius: 7,
            pointHoverBackgroundColor: "#fff",
            pointHoverBorderColor: color,
            pointHoverBorderWidth: 2,
            spanGaps: true
        });

        chartBodyDimensions = new Chart(ctx, {
            type: "line",
            data: {
                labels: data.map(d => d.date),
                datasets: [
                    makeDs("Грудь (см)",  data.map(d => d.chest), "#6366f1"),
                    makeDs("Талия (см)",  data.map(d => d.waist), "#10b981"),
                    makeDs("Бёдра (см)", data.map(d => d.hips),  "#0ea5e9")
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: "index", intersect: false },
                plugins: {
                    legend: baseLegend(),
                    tooltip: { ...baseTooltip(), callbacks: { label: item => ` ${item.dataset.label}: ${item.parsed.y} см` } }
                },
                scales: baseScales(null, "см")
            }
        });
    }

    // ── Daily calories line chart ──
    function renderDailyCaloriesChart(dailyStats) {
        const ctx = document.getElementById("chartDailyCalories").getContext("2d");
        if (chartDailyCalories) chartDailyCalories.destroy();

        const labels       = dailyStats.map(d => d.day);
        const burnedValues = dailyStats.map(d => d.caloriesBurned);
        const gainedValues = dailyStats.map(d => d.caloriesGained);

        const gradBurned = makeGradient(ctx, "rgba(244,63,94,0.35)", "rgba(244,63,94,0.0)", 220);
        const gradGained = makeGradient(ctx, "rgba(249,115,22,0.25)", "rgba(249,115,22,0.0)", 220);

        chartDailyCalories = new Chart(ctx, {
            type: "line",
            data: {
                labels,
                datasets: [
                    {
                        label: "Сожжено",
                        data: burnedValues,
                        borderColor: "#f43f5e",
                        borderWidth: 2.5,
                        backgroundColor: gradBurned,
                        fill: true,
                        tension: 0.4,
                        pointRadius: 3,
                        pointBackgroundColor: "#f43f5e",
                        pointHoverRadius: 7,
                        pointHoverBackgroundColor: "#fff",
                        pointHoverBorderColor: "#f43f5e",
                        pointHoverBorderWidth: 2
                    },
                    {
                        label: "Получено",
                        data: gainedValues,
                        borderColor: "#f97316",
                        borderWidth: 2.5,
                        backgroundColor: gradGained,
                        fill: true,
                        tension: 0.4,
                        pointRadius: 3,
                        pointBackgroundColor: "#f97316",
                        pointHoverRadius: 7,
                        pointHoverBackgroundColor: "#fff",
                        pointHoverBorderColor: "#f97316",
                        pointHoverBorderWidth: 2
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: "index", intersect: false },
                plugins: {
                    legend: baseLegend(),
                    tooltip: { ...baseTooltip(), callbacks: { title: items => `День ${items[0].label}`, label: item => ` ${item.dataset.label}: ${item.parsed.y} ккал` } }
                },
                scales: baseScales("День", "Калории (ккал)")
            }
        });
    }

    // ── Type breakdown doughnut ──
    function renderTypeBreakdownChart(typeBreakdown) {
        const ctx = document.getElementById("chartTypeBreakdown").getContext("2d");
        if (chartTypeBreakdown) chartTypeBreakdown.destroy();

        const filtered = typeBreakdown.filter(t => t.count > 0);
        const labels   = filtered.map(t => {
            const m = TYPE_META[t.type] || { emoji: "📋", label: t.type };
            return `${m.emoji} ${m.label}`;
        });
        const values = filtered.map(t => t.count);
        const colors = filtered.map(t => (TYPE_META[t.type] || { color: "#94a3b8" }).color);

        if (filtered.length === 0) {
            chartTypeBreakdown = new Chart(ctx, {
                type: "doughnut",
                data: {
                    labels: ["Нет тренировок"],
                    datasets: [{ data: [1], backgroundColor: [isDark() ? "#1e293b" : "#f1f5f9"], borderWidth: 0 }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: { legend: { display: false }, tooltip: { enabled: false } }
                }
            });
            return;
        }

        const dark = isDark();
        chartTypeBreakdown = new Chart(ctx, {
            type: "doughnut",
            data: {
                labels,
                datasets: [{
                    data: values,
                    backgroundColor: colors,
                    borderWidth: 3,
                    borderColor: dark ? "#0f172a" : "#ffffff",
                    hoverBorderWidth: 4,
                    hoverOffset: 8
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                cutout: "68%",
                plugins: {
                    legend: baseLegend(),
                    tooltip: {
                        ...baseTooltip(),
                        callbacks: { label: item => ` ${item.label}: ${item.parsed} тр.` }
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

        const gradient = makeGradient(ctx, "rgba(16,185,129,0.35)", "rgba(16,185,129,0.0)", 220);

        chartMonthlyTrend = new Chart(ctx, {
            type: "line",
            data: {
                labels,
                datasets: [{
                    label: "Дистанция (км)",
                    data: values,
                    borderColor: "#10b981",
                    borderWidth: 2.5,
                    backgroundColor: gradient,
                    fill: true,
                    tension: 0.4,
                    pointRadius: 4,
                    pointBackgroundColor: "#10b981",
                    pointHoverRadius: 7,
                    pointHoverBackgroundColor: "#fff",
                    pointHoverBorderColor: "#10b981",
                    pointHoverBorderWidth: 2
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: "index", intersect: false },
                plugins: {
                    legend: { display: false },
                    tooltip: { ...baseTooltip(), callbacks: { label: item => ` ${item.parsed.y} км` } }
                },
                scales: baseScales("Месяц", "Дистанция (км)")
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
    //  AI Fitness Coach
    // ═══════════════════════════════════════════
    let rawAiResultHtml = "";

    document.getElementById("btnAiAnalyze")?.addEventListener("click", async () => {
        const modal = new bootstrap.Modal(document.getElementById('aiModal'));
        modal.show();

        document.getElementById('aiLoading').classList.remove('d-none');
        document.getElementById('aiResult').classList.add('d-none');
        document.getElementById('aiModalFooter').classList.add('d-none');
        document.getElementById('aiResult').innerHTML = '';

        if (!window.aiConfig || !window.aiConfig.model) {
            document.getElementById('aiLoading').classList.add('d-none');
            document.getElementById('aiResult').classList.remove('d-none');
            document.getElementById('aiResult').innerHTML = '<div class="alert alert-danger">AI Model is not configured. Please go to your Profile settings to configure it.</div>';
            return;
        }

        const year = $year.value;
        const month = $month.value;
        const monthName = MONTH_NAMES[parseInt(month, 10) - 1];

        try {
            // Refetch current month's data directly to construct the prompt
            const [dashRes, weightRes, dimsRes] = await Promise.all([
                fetch(`/Dashboard/ChartData?year=${year}&month=${month}`),
                fetch('/BodyWeight/ChartData'),
                fetch('/BodyDimension/ChartData')
            ]);

            const [dashData, weightData, dimsData] = await Promise.all([
                dashRes.json(),
                weightRes.ok ? weightRes.json() : [],
                dimsRes.ok ? dimsRes.json() : []
            ]);

            const s = dashData.summary || {};
            const weights = weightData || [];
            const dims = dimsData || [];

            let prompt = `Act as a professional fitness coach. Analyze my shape and provide a detailed summary. 
Include: what is going well, what can be improved, food advices, and training advices.
IMPORTANT: Your response MUST be entirely in Russian.
IMPORTANT: Do NOT use LaTeX formatting or math formulas (e.g., do not use $...$ or \\text{}). Use plain text.

Data for ${monthName} ${year}:
Total Workouts: ${s.totalWorkouts || 0}
Total Distance: ${s.totalDistanceKm ? s.totalDistanceKm.toFixed(1) : 0} km
Calories Burned: ${s.totalCaloriesBurned || 0} kcal
Calories Gained: ${s.totalCaloriesGained || 0} kcal
Net Calories: ${s.netCalories || 0} kcal
Current Weight: ${s.currentWeightKg || 'N/A'} kg

Weight Dynamics (Recent):
${weights.slice(-5).map(w => `${w.date}: ${w.weight}kg`).join('\n')}

Body Dimensions (Recent):
${dims.slice(-3).map(d => `${d.date}: Chest ${d.chest}cm, Waist ${d.waist}cm, Hips ${d.hips}cm`).join('\n')}
`;

            const url = '/api/ai/analyze';

            const controller = new AbortController();
            const timeoutId = setTimeout(() => controller.abort(), 10 * 60 * 1000); // 10 mins timeout
            
            const response = await fetch(url, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    model: window.aiConfig.model,
                    prompt: prompt
                }),
                signal: controller.signal
            });

            if (!response.ok) {
                throw new Error('Failed to start AI task');
            }

            const data = await response.json();
            const taskId = data.taskId;

            // Poll for result
            let text = null;
            while (true) {
                await new Promise(r => setTimeout(r, 2000)); // wait 2s
                
                const statusRes = await fetch(`/api/ai/analyze/${taskId}`, { signal: controller.signal });
                
                if (statusRes.status === 202) {
                    continue; // still processing
                }
                
                if (!statusRes.ok) {
                    const errData = await statusRes.json().catch(() => ({}));
                    throw new Error(errData.error || `HTTP ${statusRes.status}`);
                }

                text = await statusRes.text();
                break;
            }

            clearTimeout(timeoutId);
            
            if (!text || text.trim() === '') {
                throw new Error("The AI server returned an empty response. It might be dropping large prompts via query string.");
            }

            // If the server returned JSON instead of plain text, extract the message
            try {
                const jsonObj = JSON.parse(text);
                if (jsonObj && typeof jsonObj === 'object') {
                    // Try common response fields (OpenAI / Ollama / Custom)
                    if (jsonObj.choices && jsonObj.choices.length > 0) {
                        const choice = jsonObj.choices[0];
                        if (choice.message && choice.message.content) {
                            text = choice.message.content;
                        } else if (choice.text) {
                            text = choice.text;
                        }
                    } else {
                        text = jsonObj.message || jsonObj.response || jsonObj.text || jsonObj.content || text;
                    }
                }
            } catch (e) {
                // Not JSON, ignore
            }

            // Basic markdown to html
            rawAiResultHtml = text
                .replace(/^### (.*$)/gim, '<h4>$1</h4>')
                .replace(/^## (.*$)/gim, '<h3>$1</h3>')
                .replace(/^# (.*$)/gim, '<h2>$1</h2>')
                .replace(/\*\*(.*?)\*\*/gim, '<strong>$1</strong>')
                .replace(/\*(.*?)\*/gim, '<em>$1</em>')
                .replace(/\n/gim, '<br>');

            document.getElementById('aiLoading').classList.add('d-none');
            document.getElementById('aiResult').classList.remove('d-none');
            document.getElementById('aiModalFooter').classList.remove('d-none');
            document.getElementById('aiResult').innerHTML = rawAiResultHtml;

        } catch (error) {
            document.getElementById('aiLoading').classList.add('d-none');
            document.getElementById('aiResult').classList.remove('d-none');
            document.getElementById('aiModalFooter').classList.remove('d-none'); // Show footer so user can close modal easily
            document.getElementById('aiResult').innerHTML = `<div class="alert alert-danger">Ошибка: ${error.message}</div>`;
        }
    });

    document.getElementById("btnSaveAiReport")?.addEventListener("click", () => {
        const monthName = MONTH_NAMES[parseInt($month.value, 10) - 1];
        const htmlContent = `
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset="utf-8">
            <title>AI Fitness Coach Report</title>
            <style>
                body { font-family: system-ui, -apple-system, sans-serif; line-height: 1.6; max-width: 800px; margin: 0 auto; padding: 20px; }
                h1, h2, h3, h4 { color: #333; }
            </style>
        </head>
        <body>
            <h1>AI Fitness Coach Report - ${monthName} ${$year.value}</h1>
            ${rawAiResultHtml}
        </body>
        </html>`;

        const blob = new Blob([htmlContent], { type: 'text/html' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `AI_Fitness_Report_${$year.value}_${$month.value}.html`;
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        URL.revokeObjectURL(url);
    });

    // ═══════════════════════════════════════════
    //  Init
    // ═══════════════════════════════════════════
    document.addEventListener("DOMContentLoaded", () => {
        initSelectors();
        loadData();
    });
})();
