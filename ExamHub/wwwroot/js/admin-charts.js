(function () {
    if (typeof Chart === "undefined") {
        console.warn("Chart.js is not loaded.");
        return;
    }

    Chart.defaults.color = "#94a3b8";
    Chart.defaults.borderColor = "rgba(148, 163, 184, 0.14)";
    Chart.defaults.font.family = "inherit";

    const palette = {
        blue: "#3b82f6",
        blueSoft: "rgba(59, 130, 246, 0.22)",
        cyan: "#06b6d4",
        cyanSoft: "rgba(6, 182, 212, 0.22)",
        green: "#22c55e",
        greenSoft: "rgba(34, 197, 94, 0.22)",
        amber: "#f59e0b",
        amberSoft: "rgba(245, 158, 11, 0.22)",
        red: "#ef4444",
        redSoft: "rgba(239, 68, 68, 0.22)",
        purple: "#8b5cf6",
        purpleSoft: "rgba(139, 92, 246, 0.22)"
    };

    const tooltipDarkConfig = {
        backgroundColor: "#0f172a",
        titleColor: "#f8fafc",
        bodyColor: "#e2e8f0",
        borderColor: "rgba(59, 130, 246, 0.45)",
        borderWidth: 1,
        padding: 10,
        cornerRadius: 10
    };

    function renderBarChart(canvasId, labels, values, colors, horizontal = false) {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return null;

        return new Chart(canvas.getContext("2d"), {
            type: "bar",
            data: {
                labels: labels,
                datasets: [{
                    data: values,
                    backgroundColor: colors,
                    borderColor: colors,
                    borderWidth: 1,
                    borderRadius: 8,
                    maxBarThickness: 42
                }]
            },
            options: {
                indexAxis: horizontal ? "y" : "x",
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: tooltipDarkConfig
                },
                scales: {
                    x: {
                        beginAtZero: true,
                        grid: { color: "rgba(148, 163, 184, 0.1)" },
                        ticks: { color: "#cbd5e1", precision: 0 }
                    },
                    y: {
                        beginAtZero: !horizontal,
                        grid: { color: "rgba(148, 163, 184, 0.1)" },
                        ticks: { color: "#cbd5e1", precision: 0 }
                    }
                }
            }
        });
    }

    function renderDoughnutChart(canvasId, labels, values, colors) {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return null;

        return new Chart(canvas.getContext("2d"), {
            type: "doughnut",
            data: {
                labels: labels,
                datasets: [{
                    data: values,
                    backgroundColor: colors,
                    borderColor: "#111827",
                    borderWidth: 2,
                    hoverOffset: 6
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                cutout: "62%",
                plugins: {
                    legend: {
                        position: "bottom",
                        labels: {
                            color: "#e2e8f0",
                            padding: 14,
                            usePointStyle: true
                        }
                    },
                    tooltip: tooltipDarkConfig
                }
            }
        });
    }

    function renderLineChart(canvasId, labels, values, labelText = "النشاط") {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return null;

        return new Chart(canvas.getContext("2d"), {
            type: "line",
            data: {
                labels: labels,
                datasets: [{
                    label: labelText,
                    data: values,
                    borderColor: palette.cyan,
                    backgroundColor: palette.cyanSoft,
                    fill: true,
                    tension: 0.35,
                    pointRadius: 4,
                    pointHoverRadius: 6,
                    pointBackgroundColor: palette.blue,
                    pointBorderColor: "#f8fafc",
                    pointBorderWidth: 1.5
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: tooltipDarkConfig
                },
                scales: {
                    x: {
                        grid: { color: "rgba(148, 163, 184, 0.08)" },
                        ticks: { color: "#cbd5e1" }
                    },
                    y: {
                        beginAtZero: true,
                        grid: { color: "rgba(148, 163, 184, 0.1)" },
                        ticks: { color: "#cbd5e1", precision: 0 }
                    }
                }
            }
        });
    }

    window.ExamHubAdminCharts = {
        palette,
        renderBarChart,
        renderDoughnutChart,
        renderLineChart
    };
})();