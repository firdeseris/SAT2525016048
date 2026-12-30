const charts = new Map();
const palette = ["#1f77b4", "#ff7f0e", "#2ca02c", "#d62728", "#9467bd", "#8c564b", "#e377c2", "#7f7f7f", "#bcbd22", "#17becf"];

export function remove(id) {
    charts.get(id)?.destroy();
    charts.delete(id);
}

export function draw(id, canvas, type, series, xAxisLabel = "", yAxisLabel = "", legendTitle = "") {
    remove(id);
    if (!canvas?.isConnected) return;
    const labels = [...new Set(series.flatMap(item => item.points.map(point => point.category)))];
    const datasets = series.map((item, index) => {
        const values = new Map(item.points.map(point => [point.category, point.value]));
        const color = palette[index % palette.length];
        return {
            label: item.name,
            data: labels.map(label => type === "pie" ? Math.max(0, values.get(label) ?? 0) : values.get(label) ?? 0),
            backgroundColor: type === "pie" ? labels.map((_, i) => palette[i % palette.length]) : color,
            borderColor: type === "pie" ? "#fff" : color,
            borderWidth: 2,
            tension: 0,
            pointRadius: 4
        };
    });
    charts.set(id, new Chart(canvas, {
        type,
        data: { labels, datasets },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            animation: false,
            plugins: {
                legend: {
                    display: true,
                    position: "bottom",
                    title: { display: Boolean(legendTitle), text: legendTitle }
                }
            },
            ...(type === "pie" ? {} : {
                scales: {
                    x: { title: { display: Boolean(xAxisLabel), text: xAxisLabel } },
                    y: {
                        beginAtZero: true,
                        title: { display: Boolean(yAxisLabel), text: yAxisLabel }
                    }
                }
            })
        }
    }));
}
