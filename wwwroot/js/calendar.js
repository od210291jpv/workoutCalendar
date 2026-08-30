// ──────────────────────────────────────────────
//  Workout Calendar – FullCalendar v6
// ──────────────────────────────────────────────
(function () {
    'use strict';

    // Workout type → emoji + label mapping
    const TYPE_META = {
        Running:  { emoji: '🏃', label: 'Running'  },
        Cycling:  { emoji: '🚴', label: 'Cycling'  },
        Swimming: { emoji: '🏊', label: 'Swimming' },
        Gym:      { emoji: '🏋️', label: 'Gym'      },
        Yoga:     { emoji: '🧘', label: 'Yoga'     },
        HIIT:     { emoji: '⚡', label: 'HIIT'     },
        Other:    { emoji: '📋', label: 'Other'    }
    };

    // ── Build a rich tooltip string for an event ──
    function buildTooltip(event) {
        const ext = event.extendedProps || {};
        
        if (ext.type === 'Food') {
            return `🍔 Food: ${ext.caloriesGained} kcal`;
        }
        if (ext.type === 'Weight') {
            return `⚖️ Weight: ${ext.weightKg} kg`;
        }
        
        const meta = TYPE_META[ext.type] || TYPE_META.Other;
        const parts = [`${meta.emoji} ${meta.label}`];

        if (ext.distanceKm != null) parts.push(`${ext.distanceKm} km`);
        if (ext.caloriesBurned != null) parts.push(`${ext.caloriesBurned} kcal`);
        if (ext.durationMinutes != null) parts.push(`${ext.durationMinutes} min`);

        return parts.join(' · ');
    }

    // ── Initialize FullCalendar ──
    const calendarEl = document.getElementById('calendar');
    if (!calendarEl) return;

    const calendar = new FullCalendar.Calendar(calendarEl, {
        initialView: 'dayGridMonth',
        headerToolbar: {
            left: 'prev,next today',
            center: 'title',
            right: 'dayGridMonth,listWeek'
        },
        height: 'auto',
        firstDay: 1, // Monday
        // Use a function-based event source for reliable month navigation
        events: function (info, successCallback, failureCallback) {
            // Знаходимо дату рівно посередині видимої сітки календаря
            const midDate = new Date((info.start.getTime() + info.end.getTime()) / 2);

            // Тепер беремо рік та місяць саме з цієї центральної дати
            const year = midDate.getFullYear();
            const month = midDate.getMonth() + 1;

            fetch(`/Workout/CalendarData?year=${year}&month=${month}`, {
                headers: { 'Accept': 'application/json' }
            })
                .then(function (r) {
                    if (!r.ok) throw new Error('HTTP ' + r.status);
                    return r.json();
                })
                .then(successCallback)
                .catch(function (err) {
                    console.error('Calendar data fetch failed:', err);
                    failureCallback(err);
                });
        },
        // Click on an event → navigate to details
        eventClick: function (info) {
            info.jsEvent.preventDefault();
            const url = info.event.url;
            if (url) {
                window.location.href = url;
            }
        },
        // Set a native tooltip on each event element
        eventDidMount: function (info) {
            info.el.title = buildTooltip(info.event);
        },
        // Click on an empty date cell → open Create form with that date
        dateClick: function (info) {
            const dateStr = info.dateStr; // "yyyy-MM-dd"
            window.location.href = `/Workout/Create?date=${dateStr}`;
        }
    });

    calendar.render();

    // ── "Add Workout" button → Create page with today's date ──
    const addBtn = document.getElementById('addWorkoutBtn');
    if (addBtn) {
        addBtn.addEventListener('click', function () {
            const today = new Date().toISOString().split('T')[0];
            window.location.href = `/Workout/Create?date=${today}`;
        });
    }
})();
