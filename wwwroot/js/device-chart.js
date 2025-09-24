// Device Chart JavaScript

// Khai báo biến toàn cục
let deviceChart;
let realTimeInterval;
let isRealTime = false;
let currentDeviceId = null;
let selectedParameters = []; // Array chứa tối đa 4 parameter codes
let connectionCheckInterval;

/**
 * Tạo dataset cho một parameter.
 * @param {string} parameterCode Mã parameter.
 * @param {string} parameterName Tên parameter.
 * @param {string} unit Đơn vị.
 * @param {number} index Index của parameter (0-3).
 * @returns {Object} Dataset object cho Chart.js.
 */
function createDataset(parameterCode, parameterName, unit, index) {
    const colors = [
        { border: 'rgb(75, 192, 192)', background: 'rgba(75, 192, 192, 0.2)' },
        { border: 'rgb(255, 99, 132)', background: 'rgba(255, 99, 132, 0.2)' },
        { border: 'rgb(54, 162, 235)', background: 'rgba(54, 162, 235, 0.2)' },
        { border: 'rgb(255, 205, 86)', background: 'rgba(255, 205, 86, 0.2)' }
    ];

    return {
        label: `${parameterName} (${unit})`,
        data: [],
        borderColor: colors[index].border,
        backgroundColor: colors[index].background,
        tension: 0.1,
        pointRadius: 3,
        pointHoverRadius: 5,
        borderWidth: 2,
        parameterCode: parameterCode // Lưu parameter code để reference
    };
}

/**
 * Khởi tạo biểu đồ Chart.js.
 * Cấu hình trục X là 'time' để hiển thị dữ liệu thời gian chính xác.
 */
function initializeChart() {
    console.log('=== initializeChart START ===');
    const ctx = document.getElementById('deviceChart');
    console.log('Chart canvas element:', ctx);

    if (!ctx) {
        console.error('Chart canvas element not found!');
        return;
    }

    // Nếu biểu đồ đã tồn tại, hủy bỏ nó trước khi tạo mới để tránh lỗi
    if (deviceChart) {
        deviceChart.destroy();
        console.log('Existing chart destroyed.');
    }

        deviceChart = new Chart(ctx, {
        type: 'line',
        data: {
            labels: [], // Labels sẽ là các đối tượng Date
            datasets: [] // Sẽ được thêm động dựa trên parameters được chọn
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: {
                title: {
                    display: true,
                    text: 'Biểu đồ dữ liệu' // Tiêu đề sẽ được cập nhật động
                },
                legend: {
                    display: true,
                    position: 'top'
                },
                tooltip: {
                    mode: 'index',
                    intersect: false,
                    callbacks: {
                        label: function(context) {
                            let label = context.dataset.label || '';
                            if (label) {
                                label += ': ';
                            }
                            if (context.parsed.y !== null) {
                                label += context.parsed.y.toFixed(2);
                            }
                            return label;
                        },
                        // Cấu hình tooltip để hiển thị thời gian dễ đọc hơn
                        title: function(context) {
                            if (context[0] && context[0].label) {
                                // context[0].label ở đây là đối tượng Date được định dạng bởi time scale
                                return new Date(context[0].label).toLocaleString('vi-VN', {
                                    year: 'numeric',
                                    month: 'numeric',
                                    day: 'numeric',
                                    hour: '2-digit',
                                    minute: '2-digit',
                                    second: '2-digit',
                                    hour12: false // Sử dụng định dạng 24h
                                });
                            }
                            return '';
                        }
                    }
                }
            },
            scales: {
                x: {
                    type: 'time', // <-- Thay đổi quan trọng: sử dụng trục thời gian
                    time: {
                        // adapter specific options (ví dụ: date-fns)
                        parser: 'yyyy-MM-dd HH:mm:ss', // Định dạng đầu vào nếu cần thiết (thường không cần nếu API trả về ISO 8601)
                        tooltipFormat: 'yyyy-MM-dd HH:mm:ss', // Định dạng cho tooltip
                        displayFormats: {
                            millisecond: 'HH:mm:ss.SSS',
                            second: 'HH:mm:ss',
                            minute: 'HH:mm',
                            hour: 'HH:mm',
                            day: 'dd/MM',
                            week: 'dd/MM',
                            month: 'MM/yyyy',
                            quarter: 'qqq yyyy',
                            year: 'yyyy'
                        }
                    },
                    title: {
                        display: true,
                        text: 'Thời gian'
                    }
                },
                y: {
                    type: 'linear',
                    display: true,
                    position: 'left',
                    title: {
                        display: true,
                        text: 'Giá trị'
                    },
                    beginAtZero: false
                }
            },
            elements: {
                point: {
                    radius: 3,
                    hoverRadius: 5
                },
                line: {
                    tension: 0.1
                }
            }
        }
    });
    console.log('Chart initialized successfully');
    console.log('=== initializeChart END ===');
}

/**
 * Bắt đầu chế độ monitoring thời gian thực.
 */
async function startMonitoring() {
    if (!currentDeviceId || !selectedParameters || selectedParameters.length === 0) {
        showNotification('Vui lòng chọn thiết bị và ít nhất một tham số trước', 'warning');
        return;
    }

    if (isRealTime) {
        showNotification('Đang monitoring rồi', 'info');
        return;
    }

    // Kiểm tra kết nối trước khi bắt đầu monitoring
    const isConnected = await checkDeviceConnection(currentDeviceId);
    if (!isConnected) {
        showNotification('Thiết bị không kết nối. Không thể bắt đầu monitoring.', 'error');
        return;
    }

    isRealTime = true;
    document.getElementById('startMonitoring').disabled = true;
    document.getElementById('stopMonitoring').disabled = false;

    // Cập nhật mỗi 10 giây (đồng bộ với backend service)
    realTimeInterval = setInterval(() => {
        loadMultipleParameterData(currentDeviceId, selectedParameters, true);
    }, 10000);

    console.log('Bắt đầu real-time monitoring (10s interval)');
    showNotification('Bắt đầu monitoring thành công - Cập nhật mỗi 10 giây', 'success');
}

/**
 * Dừng chế độ monitoring thời gian thực.
 */
function stopMonitoring() {
    if (!isRealTime) {
        showNotification('Chưa bắt đầu monitoring', 'info');
        return;
    }

    isRealTime = false;
    document.getElementById('startMonitoring').disabled = false;
    document.getElementById('stopMonitoring').disabled = true;

    if (realTimeInterval) {
        clearInterval(realTimeInterval);
        realTimeInterval = null;
    }

    console.log('Dừng real-time monitoring');
    showNotification('Đã dừng monitoring', 'info');
}

/**
 * Đặt lại biểu đồ và các thống kê về trạng thái ban đầu.
 */
function resetChart() {
    if (deviceChart) {
        deviceChart.data.labels = [];
        deviceChart.data.datasets = [];
        deviceChart.update('active'); // Sử dụng 'active' để cập nhật mượt mà
    }

    // Reset thống kê
    document.getElementById('currentValue').textContent = '--';
    document.getElementById('minValue').textContent = '--';
    document.getElementById('maxValue').textContent = '--';
    document.getElementById('avgValue').textContent = '--';
    document.getElementById('currentLabel').textContent = 'Giá trị hiện tại'; // Reset nhãn
    
    // Reset chart title
    const chartTitle = document.getElementById('chartTitle');
    if (chartTitle) {
        chartTitle.textContent = 'Biểu đồ dữ liệu';
    }
    
    showNotification('Đã reset chart', 'info');
}

/**
 * Xuất dữ liệu biểu đồ ra file CSV.
 */
async function exportChartData() {
    if (!currentDeviceId || !selectedParameters || selectedParameters.length === 0) {
        showNotification('Vui lòng chọn thiết bị và ít nhất một tham số trước', 'warning');
        return;
    }

    try {
        showLoading('Đang xuất dữ liệu...');

        // Thu thập dữ liệu từ tất cả parameters đã chọn
        const allData = [];
        
        for (const parameterCode of selectedParameters) {
            try {
                const response = await fetch(`/api/devicechart/device/${currentDeviceId}/parameter/${parameterCode}?limit=10000`);
                if (!response.ok) {
                    console.warn(`Failed to load data for parameter ${parameterCode}`);
                    continue;
                }
                
                const result = await response.json();
                if (result.data && result.data.length > 0) {
                    allData.push({
                        parameterCode: parameterCode,
                        parameterName: result.parameter?.name || parameterCode,
                        unit: result.parameter?.unit || '',
                        data: result.data
                    });
                }
            } catch (error) {
                console.error(`Error loading data for parameter ${parameterCode}:`, error);
            }
        }

        if (allData.length === 0) {
            showNotification('Không có dữ liệu để xuất', 'warning');
            return;
        }

        // Tạo CSV data với tất cả parameters
        const csvData = [];
        const timeMap = new Map(); // Map để group data theo thời gian
        
        // Thu thập tất cả thời gian unique
        allData.forEach(paramData => {
            paramData.data.forEach(item => {
                const timeKey = new Date(item.readingTime).toISOString();
                if (!timeMap.has(timeKey)) {
                    timeMap.set(timeKey, {
                        Thời_gian: new Date(item.readingTime).toLocaleString('vi-VN', {
                            year: 'numeric',
                            month: 'numeric',
                            day: 'numeric',
                            hour: '2-digit',
                            minute: '2-digit',
                            second: '2-digit',
                            hour12: false
                        })
                    });
                }
            });
        });

        // Thêm dữ liệu cho từng parameter
        allData.forEach(paramData => {
            const paramName = paramData.parameterName;
            const unit = paramData.unit;
            
            paramData.data.forEach(item => {
                const timeKey = new Date(item.readingTime).toISOString();
                const timeEntry = timeMap.get(timeKey);
                if (timeEntry) {
                    timeEntry[`${paramName} (${unit})`] = item.value;
                }
            });
        });

        // Chuyển Map thành Array và sắp xếp theo thời gian
        csvData.push(...Array.from(timeMap.values()).sort((a, b) => 
            new Date(a.Thời_gian).getTime() - new Date(b.Thời_gian).getTime()
        ));

        const paramNames = allData.map(d => d.parameterName).join('_');
        downloadCSV(csvData, `device_${currentDeviceId}_${paramNames}_${new Date().toISOString().split('T')[0]}.csv`);
        showNotification('Xuất dữ liệu thành công', 'success');
    } catch (error) {
        console.error('Lỗi xuất dữ liệu:', error);
        showNotification('Lỗi khi xuất dữ liệu: ' + error.message, 'error');
    } finally {
        hideLoading();
    }
}

/**
 * Tạo và tải xuống file CSV.
 * @param {Array<Object>} data Dữ liệu cần xuất.
 * @param {string} filename Tên file.
 */
function downloadCSV(data, filename) {
    if (!data || data.length === 0) {
        showNotification('Không có dữ liệu để xuất', 'warning');
        return;
    }

    // Tạo header
    const headers = Object.keys(data[0]);
    let csvContent = '\ufeff'; // UTF-8 BOM cho Excel
    csvContent += headers.map(header => `"${header}"`).join(',') + '\n'; // Bọc header trong dấu ngoặc kép

    // Thêm dữ liệu
    data.forEach(row => {
        const values = headers.map(header => {
            let value = row[header];
            // Xử lý giá trị null/undefined thành chuỗi rỗng
            if (value === null || typeof value === 'undefined') {
                value = '';
            }
            // Chuyển đổi tất cả thành chuỗi để xử lý escape
            value = String(value);
            // Escape dấu ngoặc kép và bọc trong dấu ngoặc kép nếu có dấu phẩy hoặc dấu ngoặc kép
            if (value.includes(',') || value.includes('"') || value.includes('\n')) {
                return `"${value.replace(/"/g, '""')}"`;
            }
            return value;
        });
        csvContent += values.join(',') + '\n';
    });

    // Tạo và download file
    const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' });
    const link = document.createElement('a');
    link.href = URL.createObjectURL(blob);
    link.download = filename;
    document.body.appendChild(link); // Cần thêm vào DOM để có thể click
    link.click();
    document.body.removeChild(link); // Xóa khỏi DOM sau khi click
    URL.revokeObjectURL(link.href);
}

/**
 * Tải danh sách thiết bị từ API.
 * Ưu tiên sử dụng dữ liệu 'window.devices' nếu có sẵn.
 */
async function loadDevices() {
    console.log('=== loadDevices START ===');
    let devices = [];

    try {
        if (window.devices && window.devices.length > 0) {
            console.log('Using devices from window.devices:', window.devices);
            devices = window.devices;
        } else {
            console.log('Loading devices from API...');
            showLoading('Đang tải danh sách thiết bị...');

            const response = await fetch('/api/devicechart/devices');
            console.log('API Response status:', response.status);

            if (!response.ok) {
                const errorText = await response.text();
                console.error('API Error:', errorText);
                throw new Error('Lỗi khi tải danh sách thiết bị');
            }

            devices = await response.json();
            console.log('API Response devices:', devices);
        }

        const select = document.getElementById('deviceSelect');
        console.log('Device select element:', select);

        if (!select) {
            console.error('Device select element not found!');
            return;
        }

        select.innerHTML = '<option value="">-- Chọn thiết bị --</option>';

        devices.forEach((device, index) => {
            console.log(`Device ${index + 1}:`, device);
            const option = document.createElement('option');
            option.value = device.id;
            option.textContent = `${device.name} (${device.ipAddress || device.status || 'N/A'})`; // Hiển thị IP hoặc Status
            
            // Ưu tiên deviceId từ URL, sau đó mới đến defaultDeviceId
            if (device.id === window.defaultDeviceId) {
                option.selected = true;
                currentDeviceId = device.id;
                console.log('Set selected device ID:', currentDeviceId);
            }
            select.appendChild(option);
            console.log(`Added device option: ${device.id} - ${device.name}`);
        });

        showNotification(`Đã tải ${devices.length} thiết bị`, 'success');

        // Nếu có thiết bị mặc định, load parameters
        if (currentDeviceId) {
            console.log('Auto-loading parameters for default device:', currentDeviceId);
            // Đảm bảo cập nhật UI sau khi parameters được tải
            await loadDeviceParameters(currentDeviceId);
        }

    } catch (error) {
        console.error('Lỗi load devices:', error);
        showNotification('Lỗi khi tải danh sách thiết bị: ' + error.message, 'error');
    } finally {
        hideLoading();
    }
    console.log('=== loadDevices END ===');
}

/**
 * Tải danh sách tham số của thiết bị từ API.
 * @param {string} deviceId ID của thiết bị.
 */
async function loadDeviceParameters(deviceId) {
    console.log('=== loadDeviceParameters START ===');
    console.log('Device ID:', deviceId);

    // Lấy tất cả 4 parameter selects
    const parameterSelects = [
        document.getElementById('parameterSelect1'),
        document.getElementById('parameterSelect2'),
        document.getElementById('parameterSelect3'),
        document.getElementById('parameterSelect4')
    ];

    console.log('Parameter select elements found:', parameterSelects.map((el, i) => `Select${i+1}: ${el ? 'found' : 'not found'}`));

    console.log('Parameter select elements:', parameterSelects);

    // Kiểm tra tất cả elements có tồn tại không
    if (parameterSelects.some(select => !select)) {
        console.error('Some parameter select elements not found!');
        return;
    }

    // Disable tất cả selects và reset content
    parameterSelects.forEach((select, index) => {
        select.disabled = true;
        select.innerHTML = `<option value="">-- Đang tải tham số ${index + 1} --</option>`;
    });
    console.log('Reset all parameter selects');

    try {
        console.log('Calling API: /api/deviceparameters/active');
        const response = await fetch('/api/deviceparameters/active');
        console.log('API Response status:', response.status);

        if (!response.ok) {
            const errorText = await response.text();
            console.error('API Error:', errorText);
            throw new Error(`HTTP ${response.status}: ${errorText}`);
        }

        const result = await response.json();
        console.log('API Response data:', result);

        const parameters = result || [];
        console.log('Parameters array:', parameters);
        console.log('Parameters length:', parameters.length);

        // Populate tất cả 4 selects với cùng danh sách parameters
        parameterSelects.forEach((select, selectIndex) => {
            select.innerHTML = `<option value="">-- Tham số ${selectIndex + 1} --</option>`;
            
            if (parameters.length === 0) {
                select.innerHTML += '<option value="">Không có tham số</option>';
                return;
            }

            parameters.forEach((param, paramIndex) => {
                console.log(`Adding parameter ${paramIndex + 1} to select ${selectIndex + 1}:`, param);

                const option = document.createElement('option');
                option.value = param.code;
                option.textContent = `${param.name}${param.unit ? ' (' + param.unit + ')' : ''}`;
                select.appendChild(option);

                console.log(`Added option: ${param.code} - ${param.name} (${param.unit})`);
            });

            select.disabled = false;
        });

        console.log('All parameter selects enabled');

        // Tự động chọn tham số đầu tiên cho select đầu tiên
        if (parameters.length > 0) {
            const firstParameter = parameters[0];
            parameterSelects[0].value = firstParameter.code;
            selectedParameters = [firstParameter.code];
            console.log('Auto-selected first parameter:', firstParameter.code);

            // Tải dữ liệu ngay sau khi chọn tham số đầu tiên
            await loadMultipleParameterData(currentDeviceId, selectedParameters);
        }

    } catch (error) {
        console.error('Lỗi load parameters:', error);
        parameterSelects.forEach((select, index) => {
            select.innerHTML = `<option value="">-- Lỗi tải tham số ${index + 1} --</option>`;
            select.disabled = true;
        });
    }

    console.log('=== loadDeviceParameters END ===');
}

/**
 * Tải dữ liệu cho nhiều parameters và cập nhật biểu đồ.
 * @param {string} deviceId ID của thiết bị.
 * @param {Array} parameterCodes Mảng các mã tham số.
 * @param {boolean} isRealTimeUpdate Có phải real-time update không.
 */
async function loadMultipleParameterData(deviceId, parameterCodes, isRealTimeUpdate = false) {
    if (!deviceId || !parameterCodes || parameterCodes.length === 0) {
        console.warn('Không đủ thông tin để tải dữ liệu.');
        return;
    }
    
    console.log(`=== loadMultipleParameterData START for Device: ${deviceId}, Parameters: ${parameterCodes.join(', ')}, RealTime: ${isRealTimeUpdate} ===`);
    
    try {
        if (!isRealTimeUpdate) {
            showLoading('Đang tải dữ liệu...');
        }
        
        // Load dữ liệu cho từng parameter
        const allData = [];
        const allParameters = [];
        
        for (const parameterCode of parameterCodes) {
            try {
                const limit = isRealTimeUpdate ? 1 : 40;
                const apiUrl = isRealTimeUpdate 
                    ? `/api/devicechart/device/${deviceId}/parameter/${parameterCode}/latest`
                    : `/api/devicechart/device/${deviceId}/parameter/${parameterCode}?limit=${limit}`;
                    
                const response = await fetch(apiUrl);
                if (!response.ok) {
                    console.warn(`Failed to load data for parameter ${parameterCode}`);
                    continue;
                }
                
                const result = await response.json();
                if (result.data && result.data.length > 0) {
                    allData.push({
                        parameterCode: parameterCode,
                        data: result.data,
                        parameter: result.parameter
                    });
                    allParameters.push(result.parameter);
                }
            } catch (error) {
                console.error(`Error loading data for parameter ${parameterCode}:`, error);
            }
        }
        
        if (allData.length === 0) {
            showNotification('Không có dữ liệu cho các tham số đã chọn', 'warning');
            resetChart();
            hideLoading();
            return;
        }
        
        // Cập nhật chart với dữ liệu từ tất cả parameters
        if (isRealTimeUpdate) {
            updateChartWithMultipleParameters(allData, allParameters, true);
        } else {
            updateChartWithMultipleParameters(allData, allParameters, false);
        }
        
        console.log(`Đã tải dữ liệu cho ${allData.length} parameters`);
        
    } catch (error) {
        console.error('Lỗi load multiple parameter data:', error);
        showNotification('Lỗi khi tải dữ liệu: ' + error.message, 'error');
        resetChart();
    } finally {
        if (!isRealTimeUpdate) {
            hideLoading();
        }
        console.log('=== loadMultipleParameterData END ===');
    }
}

/**
 * Tải dữ liệu parameter của thiết bị từ API và cập nhật biểu đồ.
 * @param {string} deviceId ID của thiết bị.
 * @param {string} parameterCode Mã tham số.
 */
async function loadDeviceParameterData(deviceId, parameterCode, isRealTimeUpdate = false) {
    if (!deviceId || !parameterCode) {
        console.warn('Không đủ thông tin để tải dữ liệu (device ID hoặc parameter code bị thiếu).');
        return;
    }
    console.log(`=== loadDeviceParameterData START for Device: ${deviceId}, Parameter: ${parameterCode}, RealTime: ${isRealTimeUpdate} ===`);
    try {
        if (!isRealTimeUpdate) {
            showLoading('Đang tải dữ liệu...');
        }
        
        // Load ban đầu: 40 điểm, Real-time: 1 điểm mới nhất
        let limit = isRealTimeUpdate ? 1 : 40;
        console.log(`Loading data with limit: ${limit} (RealTime: ${isRealTimeUpdate})`);

        // Sử dụng API khác nhau cho real-time và load ban đầu
        const apiUrl = isRealTimeUpdate 
            ? `/api/devicechart/device/${deviceId}/parameter/${parameterCode}/latest`
            : `/api/devicechart/device/${deviceId}/parameter/${parameterCode}?limit=${limit}`;
            
        const response = await fetch(apiUrl);
        if (!response.ok) {
            const errorText = await response.text();
            throw new Error(`Lỗi khi tải dữ liệu: HTTP ${response.status} - ${errorText}`);
        }

        const result = await response.json();
        let data = result.data || [];
        const parameterInfo = result.parameter;

        if (data.length === 0) {
            showNotification('Không có dữ liệu cho tham số này', 'warning');
            resetChart(); // Xóa biểu đồ cũ nếu không có dữ liệu mới
            updateStatistics([], parameterInfo); // Reset thống kê
            hideLoading();
            return;
        }

        // Sắp xếp dữ liệu theo thời gian (quan trọng cho Chart.js time scale)
        data.sort((a, b) => new Date(a.readingTime).getTime() - new Date(b.readingTime).getTime());

        // Cập nhật chart
        if (isRealTimeUpdate && data.length > 0) {
            // Nếu là real-time update, chỉ thêm điểm dữ liệu mới nhất
            addNewDataPoint(data[0], parameterInfo);
        } else {
            // Nếu là load ban đầu, cập nhật toàn bộ chart
            updateChart(data, parameterInfo);
        }

        // Cập nhật thống kê
        updateStatistics(data, parameterInfo);

        console.log(`Đã tải ${data.length} điểm dữ liệu cho ${parameterCode} (RealTime: ${isRealTimeUpdate})`);

    } catch (error) {
        console.error('Lỗi load parameter data:', error);
        showNotification('Lỗi khi tải dữ liệu: ' + error.message, 'error');
        resetChart(); // Đặt lại biểu đồ khi có lỗi
        updateStatistics([], { name: 'N/A', unit: '' }); // Đặt lại thống kê
    } finally {
        if (!isRealTimeUpdate) {
            hideLoading();
        }
        console.log('=== loadDeviceParameterData END ===');
    }
}

/**
 * Cập nhật chart với dữ liệu từ nhiều parameters.
 * @param {Array} allData Mảng dữ liệu từ tất cả parameters.
 * @param {Array} allParameters Mảng thông tin parameters.
 * @param {boolean} isRealTimeUpdate Có phải real-time update không.
 */
function updateChartWithMultipleParameters(allData, allParameters, isRealTimeUpdate = false) {
    if (!deviceChart) {
        console.error('Biểu đồ chưa được khởi tạo!');
        return;
    }

    console.log('=== updateChartWithMultipleParameters START ===');
    console.log('All data:', allData);
    console.log('All parameters:', allParameters);

    if (isRealTimeUpdate) {
        // Real-time update: thêm điểm mới cho từng parameter
        allData.forEach((dataItem, index) => {
            if (dataItem.data && dataItem.data.length > 0) {
                const newDataPoint = dataItem.data[0];
                const parameter = dataItem.parameter;
                addNewDataPointToDataset(newDataPoint, parameter, index);
            }
        });
    } else {
        // Initial load: tạo datasets mới cho tất cả parameters
        deviceChart.data.datasets = [];
        deviceChart.data.labels = [];
        
        allData.forEach((dataItem, index) => {
            const parameter = dataItem.parameter;
            const dataset = createDataset(parameter.code, parameter.name, parameter.unit, index);
            
            // Sắp xếp dữ liệu theo thời gian
            const sortedData = dataItem.data.sort((a, b) => new Date(a.readingTime).getTime() - new Date(b.readingTime).getTime());
            
            // Lấy labels từ dataset đầu tiên
            if (index === 0) {
                deviceChart.data.labels = sortedData.map(item => new Date(item.readingTime));
            }
            
            // Map dữ liệu theo thời gian
            const values = sortedData.map(item => parseFloat(item.value));
            dataset.data = values;
            
            deviceChart.data.datasets.push(dataset);
        });
        
        // Cập nhật title
        const chartTitle = document.getElementById('chartTitle');
        if (chartTitle) {
            const paramNames = allParameters.map(p => p.name).join(', ');
            chartTitle.textContent = `Biểu đồ: ${paramNames}`;
        }
    }

    deviceChart.update('active');
    console.log('=== updateChartWithMultipleParameters END ===');
}

/**
 * Thêm điểm dữ liệu mới vào dataset cụ thể.
 * @param {Object} newDataPoint Điểm dữ liệu mới.
 * @param {Object} parameter Thông tin parameter.
 * @param {number} datasetIndex Index của dataset.
 */
function addNewDataPointToDataset(newDataPoint, parameter, datasetIndex) {
    const newLabel = new Date(newDataPoint.readingTime);
    const newValue = parseFloat(newDataPoint.value);
    
    // Thêm label mới nếu chưa có
    if (!deviceChart.data.labels.some(label => label.getTime() === newLabel.getTime())) {
        deviceChart.data.labels.push(newLabel);
    }
    
    // Thêm giá trị mới vào dataset
    if (deviceChart.data.datasets[datasetIndex]) {
        deviceChart.data.datasets[datasetIndex].data.push(newValue);
        
        // Giữ tối đa 40 điểm
        if (deviceChart.data.datasets[datasetIndex].data.length > 40) {
            deviceChart.data.datasets[datasetIndex].data.shift();
        }
    }
    
    // Giữ tối đa 40 labels
    if (deviceChart.data.labels.length > 40) {
        deviceChart.data.labels.shift();
        // Shift data của tất cả datasets
        deviceChart.data.datasets.forEach(dataset => {
            if (dataset.data.length > 0) {
                dataset.data.shift();
            }
        });
    }
}

/**
 * Cập nhật dữ liệu và hiển thị của biểu đồ Chart.js.
 * @param {Array<Object>} data Dữ liệu từ API.
 * @param {Object} parameter Thông tin tham số (tên, đơn vị).
 */
function updateChart(data, parameter) {
    if (!deviceChart) {
        console.error('Biểu đồ chưa được khởi tạo!');
        return;
    }

    console.log('=== updateChart START ===');
    console.log('Data received:', data);
    console.log('Parameter:', parameter);

    // `readingTime` phải là định dạng mà `new Date()` có thể hiểu (VD: ISO 8601 string)
    // Chart.js `time` scale sẽ tự động chuyển đổi các đối tượng Date này.
    const labels = data.map(item => new Date(item.readingTime));
    const values = data.map(item => parseFloat(item.value));

    console.log('Processed labels:', labels);
    console.log('Processed values:', values);

    deviceChart.data.labels = labels;
    deviceChart.data.datasets[0].data = values;
    deviceChart.data.datasets[0].label = `${parameter.name} (${parameter.unit || ''})`; // Thêm đơn vị vào label
    deviceChart.options.plugins.title.text = `Biểu đồ ${parameter.name}`; // Cập nhật tiêu đề biểu đồ

    deviceChart.update('active'); // Cập nhật biểu đồ
    console.log('=== updateChart END ===');
}

/**
 * Thêm điểm dữ liệu mới vào biểu đồ (cho real-time updates).
 * @param {Object} newDataPoint Điểm dữ liệu mới.
 * @param {Object} parameter Thông tin tham số.
 */
function addNewDataPoint(newDataPoint, parameter) {
    if (!deviceChart) {
        console.error('Biểu đồ chưa được khởi tạo!');
        return;
    }

    console.log('=== addNewDataPoint START ===');
    console.log('New data point:', newDataPoint);
    console.log('Parameter:', parameter);

    const newLabel = new Date(newDataPoint.readingTime);
    const newValue = parseFloat(newDataPoint.value);

    console.log('New label:', newLabel);
    console.log('New value:', newValue);

    // Thêm điểm dữ liệu mới
    deviceChart.data.labels.push(newLabel);
    deviceChart.data.datasets[0].data.push(newValue);

    // Giữ tối đa 40 điểm dữ liệu
    const maxPoints = 40;
    if (deviceChart.data.labels.length > maxPoints) {
        deviceChart.data.labels.shift();
        deviceChart.data.datasets[0].data.shift();
    }

    // Cập nhật label và title
    deviceChart.data.datasets[0].label = `${parameter.name} (${parameter.unit || ''})`;
    deviceChart.options.plugins.title.text = `Biểu đồ ${parameter.name} - Real-time`;

    deviceChart.update('active');
    console.log('=== addNewDataPoint END ===');
}

/**
 * Cập nhật các giá trị thống kê (hiện tại, min, max, trung bình).
 * @param {Array<Object>} data Dữ liệu để tính toán thống kê.
 * @param {Object} parameter Thông tin tham số để cập nhật nhãn.
 */
function updateStatistics(data, parameter) {
    const currentValueElem = document.getElementById('currentValue');
    const currentLabelElem = document.getElementById('currentLabel');
    const minValueElem = document.getElementById('minValue');
    const maxValueElem = document.getElementById('maxValue');
    const avgValueElem = document.getElementById('avgValue');

    // Đảm bảo các phần tử HTML tồn tại
    if (!currentValueElem || !currentLabelElem || !minValueElem || !maxValueElem || !avgValueElem) {
        console.error('Không tìm thấy các phần tử thống kê.');
        return;
    }

    if (!data || data.length === 0) {
        currentValueElem.textContent = '--';
        currentLabelElem.textContent = 'Giá trị hiện tại';
        minValueElem.textContent = '--';
        maxValueElem.textContent = '--';
        avgValueElem.textContent = '--';
        return;
    }

    const values = data.map(item => parseFloat(item.value)).filter(v => !isNaN(v));

    if (values.length > 0) {
        const min = Math.min(...values);
        const max = Math.max(...values);
        const avg = values.reduce((a, b) => a + b, 0) / values.length;
        const current = values[values.length - 1]; // Giá trị mới nhất

        currentValueElem.textContent = current.toFixed(2);
        currentLabelElem.textContent = `${parameter.name} (${parameter.unit || ''})`; // Cập nhật nhãn hiện tại
        minValueElem.textContent = min.toFixed(2);
        maxValueElem.textContent = max.toFixed(2);
        avgValueElem.textContent = avg.toFixed(2);
    } else {
        currentValueElem.textContent = '--';
        currentLabelElem.textContent = 'Giá trị hiện tại';
        minValueElem.textContent = '--';
        maxValueElem.textContent = '--';
        avgValueElem.textContent = '--';
    }
}

/**
 * Xử lý sự kiện khi thiết bị được chọn thay đổi.
 */
async function onDeviceChange() {
    console.log('=== onDeviceChange START ===');
    const deviceId = document.getElementById('deviceSelect').value;
    console.log('Device changed to:', deviceId);

    if (deviceId) {
        currentDeviceId = deviceId;
        console.log('Current device ID set to:', currentDeviceId);

        // Dừng monitoring cũ nếu có
        if (isRealTime) {
            console.log('Stopping previous monitoring');
            stopMonitoring();
        }

        // Reset tất cả parameter selects
        const parameterSelects = [
            document.getElementById('parameterSelect1'),
            document.getElementById('parameterSelect2'),
            document.getElementById('parameterSelect3'),
            document.getElementById('parameterSelect4')
        ];

        parameterSelects.forEach((select, index) => {
            if (select) {
                select.innerHTML = `<option value="">-- Đang tải tham số ${index + 1} --</option>`;
                select.disabled = true;
                console.log(`Reset parameter select ${index + 1}`);
            } else {
                console.error(`Parameter select ${index + 1} element not found in onDeviceChange!`);
            }
        });

        selectedParameters = []; // Reset tham số khi đổi thiết bị
        resetChart(); // Reset biểu đồ khi đổi thiết bị

        // Bắt đầu kiểm tra kết nối cho thiết bị mới
        startConnectionCheck(deviceId);

        // Load parameters cho device này
        console.log('About to call loadDeviceParameters for device:', deviceId);
        try {
            await loadDeviceParameters(deviceId);
            console.log('loadDeviceParameters completed successfully');
        } catch (error) {
            console.error('Error in loadDeviceParameters:', error);
        }

        showNotification(`Đã chọn thiết bị ${deviceId}`, 'info');
    } else {
        console.log('No device selected');
        currentDeviceId = null;
        currentParameterCode = null;

        // Reset parameter select
        const parameterSelect = document.getElementById('parameterSelect');
        if (parameterSelect) {
            parameterSelect.innerHTML = '<option value="">-- Chọn tham số --</option>';
            parameterSelect.disabled = true;
        }
        resetChart(); // Reset biểu đồ khi không có thiết bị nào được chọn
    }
    console.log('=== onDeviceChange END ===');
}

/**
 * Xử lý sự kiện khi tham số được chọn thay đổi.
 */
async function onParameterChange() {
    // Lấy tất cả parameter selects
    const parameterSelects = [
        document.getElementById('parameterSelect1'),
        document.getElementById('parameterSelect2'),
        document.getElementById('parameterSelect3'),
        document.getElementById('parameterSelect4')
    ];

    // Thu thập tất cả parameter codes đã chọn
    const newSelectedParameters = [];
    parameterSelects.forEach((select, index) => {
        if (select && select.value) {
            newSelectedParameters.push(select.value);
        }
    });

    console.log('Selected parameters:', newSelectedParameters);

    if (newSelectedParameters.length > 0 && currentDeviceId) {
        selectedParameters = newSelectedParameters;

        // Dừng monitoring cũ nếu có
        if (isRealTime) {
            stopMonitoring();
        }

        // Load dữ liệu cho tất cả parameters đã chọn
        await loadMultipleParameterData(currentDeviceId, selectedParameters);

        showNotification(`Đã chọn ${selectedParameters.length} tham số`, 'info');
    } else {
        showNotification('Vui lòng chọn thiết bị và ít nhất một tham số.', 'warning');
        resetChart();
    }
}



// ===== UI HELPERS =====

/**
 * Hiển thị thông báo tạm thời trên màn hình.
 * @param {string} message Nội dung thông báo.
 * @param {string} type Loại thông báo (info, success, warning, error).
 */
function showNotification(message, type = 'info') {
    let notificationContainer = document.getElementById('notificationContainer');
    if (!notificationContainer) {
        // Tạo container nếu chưa có
        notificationContainer = document.createElement('div');
        notificationContainer.id = 'notificationContainer';
        notificationContainer.style.cssText = 'position: fixed; top: 20px; right: 20px; z-index: 9999; min-width: 300px; max-width: 90%; display: flex; flex-direction: column-reverse; gap: 10px;';
        document.body.appendChild(notificationContainer);
    }

    const notification = document.createElement('div');
    notification.className = `alert alert-${type} alert-dismissible fade show`;
    notification.setAttribute('role', 'alert');
    notification.innerHTML = `
        <span>${message}</span>
        <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>
    `;

    notificationContainer.prepend(notification); // Thêm vào đầu để thông báo mới nhất ở trên cùng

    // Tự động xóa sau 3 giây
    setTimeout(() => {
        if (notification.parentNode) {
            notification.remove();
        }
    }, 3000);
}

/**
 * Cập nhật trạng thái kết nối thiết bị.
 * @param {string} status Trạng thái kết nối (unknown, connecting, connected, disconnected).
 * @param {string} message Thông báo tùy chọn.
 */
function updateConnectionStatus(status, message = '') {
    const statusElement = document.getElementById('connectionStatus');
    if (!statusElement) return;

    const statusBadge = statusElement.querySelector('.status-badge');
    const statusText = statusElement.querySelector('.status-text');
    const chartContainer = document.querySelector('.chart-container');

    // Xóa tất cả class cũ
    statusBadge.className = 'status-badge';
    
    // Thêm class mới dựa trên status
    switch (status) {
        case 'unknown':
            statusBadge.classList.add('status-unknown');
            statusBadge.innerHTML = '<i class="fas fa-question-circle"></i><span class="status-text">Đang kiểm tra...</span>';
            break;
        case 'connecting':
            statusBadge.classList.add('status-connecting');
            statusBadge.innerHTML = '<i class="fas fa-spinner fa-spin"></i><span class="status-text">Đang kết nối...</span>';
            break;
        case 'connected':
            statusBadge.classList.add('status-connected');
            statusBadge.innerHTML = '<i class="fas fa-check-circle"></i><span class="status-text">Đã kết nối</span>';
            if (chartContainer) chartContainer.classList.remove('chart-disabled');
            break;
        case 'disconnected':
            statusBadge.classList.add('status-disconnected');
            statusBadge.innerHTML = '<i class="fas fa-times-circle"></i><span class="status-text">Không kết nối</span>';
            if (chartContainer) chartContainer.classList.add('chart-disabled');
            break;
    }

    // Cập nhật message nếu có
    if (message && statusText) {
        statusText.textContent = message;
    }

    console.log(`Connection status updated: ${status} - ${message}`);
}

/**
 * Kiểm tra trạng thái kết nối thiết bị từ API.
 * @param {number} deviceId ID của thiết bị.
 */
async function checkDeviceConnection(deviceId) {
    if (!deviceId) {
        updateConnectionStatus('unknown', 'Chưa chọn thiết bị');
        return false;
    }

    try {
        updateConnectionStatus('connecting', 'Đang kiểm tra kết nối...');
        
        const response = await fetch(`/api/deviceconnection/status/${deviceId}`);
        if (!response.ok) {
            throw new Error(`HTTP ${response.status}: ${await response.text()}`);
        }

        const result = await response.json();
        
        if (result.isConnected) {
            updateConnectionStatus('connected', 'Thiết bị đã kết nối');
            return true;
        } else {
            updateConnectionStatus('disconnected', result.errorMessage || 'Thiết bị không kết nối');
            return false;
        }
    } catch (error) {
        console.error('Error checking device connection:', error);
        updateConnectionStatus('disconnected', 'Lỗi kiểm tra kết nối');
        return false;
    }
}

/**
 * Bắt đầu kiểm tra kết nối định kỳ.
 * @param {number} deviceId ID của thiết bị.
 */
function startConnectionCheck(deviceId) {
    // Dừng kiểm tra cũ nếu có
    if (connectionCheckInterval) {
        clearInterval(connectionCheckInterval);
    }

    // Kiểm tra ngay lập tức
    checkDeviceConnection(deviceId);

    // Kiểm tra mỗi 30 giây
    connectionCheckInterval = setInterval(() => {
        checkDeviceConnection(deviceId);
    }, 30000);
}

/**
 * Dừng kiểm tra kết nối định kỳ.
 */
function stopConnectionCheck() {
    if (connectionCheckInterval) {
        clearInterval(connectionCheckInterval);
        connectionCheckInterval = null;
    }
}

/**
 * Hiển thị overlay tải dữ liệu.
 * @param {string} message Tin nhắn hiển thị trên overlay.
 */
function showLoading(message = 'Đang tải...') {
    let loading = document.getElementById('loadingOverlay');
    if (!loading) {
        loading = document.createElement('div');
        loading.id = 'loadingOverlay';
        loading.className = 'position-fixed w-100 h-100 d-flex flex-column justify-content-center align-items-center';
        loading.style.cssText = 'top: 0; left: 0; background: rgba(0,0,0,0.6); z-index: 9999; color: white;';
        loading.innerHTML = `
            <div class="spinner-border text-light" role="status">
                <span class="visually-hidden">Loading...</span>
            </div>
            <p class="mt-2" id="loadingMessage">${message}</p>
        `;
        document.body.appendChild(loading);
    } else {
        document.getElementById('loadingMessage').textContent = message;
    }
}

/**
 * Ẩn overlay tải dữ liệu.
 */
function hideLoading() {
    const loading = document.getElementById('loadingOverlay');
    if (loading) {
        loading.remove();
    }
}

// ===== EVENT LISTENERS =====

// Khởi tạo trang khi DOM đã sẵn sàng
document.addEventListener('DOMContentLoaded', async function() {
    console.log('=== DOMContentLoaded START ===');
    console.log('Device Chart initialization sequence started.');

    try {
        // Khởi tạo chart
        console.log('Initializing chart...');
        initializeChart();
        console.log('Chart initialization completed.');

        // Gắn sự kiện cho các nút
        console.log('Setting up button event listeners...');
        const startBtn = document.getElementById('startMonitoring');
        const stopBtn = document.getElementById('stopMonitoring');
        const exportBtn = document.getElementById('exportData');
        const resetBtn = document.getElementById('resetChart');

        console.log('Button elements:', { startBtn, stopBtn, exportBtn, resetBtn });

        if (startBtn) startBtn.addEventListener('click', startMonitoring);
        if (stopBtn) stopBtn.addEventListener('click', stopMonitoring);
        if (exportBtn) exportBtn.addEventListener('click', exportChartData);
        if (resetBtn) resetBtn.addEventListener('click', resetChart);

        console.log('Button event listeners set up.');

        // Gắn sự kiện cho các select
        const deviceSelect = document.getElementById('deviceSelect');
        const parameterSelects = [
            document.getElementById('parameterSelect1'),
            document.getElementById('parameterSelect2'),
            document.getElementById('parameterSelect3'),
            document.getElementById('parameterSelect4')
        ];

        console.log('=== Select Event Listener Setup ===');
        console.log('Device select element:', deviceSelect);
        console.log('Parameter select elements:', parameterSelects.map((el, i) => `Select${i+1}: ${el ? 'found' : 'not found'}`));

        if (deviceSelect) {
            console.log('Adding change event listener to deviceSelect');
            deviceSelect.addEventListener('change', onDeviceChange);
        } else {
            console.error('deviceSelect element not found!');
        }

        // Gắn event listener cho tất cả parameter selects
        parameterSelects.forEach((select, index) => {
            if (select) {
                console.log(`Adding change event listener to parameterSelect${index + 1}`);
                select.addEventListener('change', onParameterChange);
            } else {
                console.error(`parameterSelect${index + 1} element not found!`);
            }
        });

        // Khởi tạo trạng thái ban đầu của nút
        if (stopBtn) stopBtn.disabled = true;
        console.log('Initial state set up: Stop monitoring button disabled.');

        // Kiểm tra deviceId từ URL parameter
        const urlParams = new URLSearchParams(window.location.search);
        const urlDeviceId = urlParams.get('deviceId');
        
        if (urlDeviceId) {
            console.log('Device ID from URL parameter:', urlDeviceId);
            window.defaultDeviceId = parseInt(urlDeviceId);
        }

        // Load danh sách thiết bị và tự động load parameters nếu có device mặc định
        console.log('Loading devices...');
        await loadDevices(); // Đợi loadDevices hoàn thành trước khi kết thúc DOMContentLoaded
        console.log('Devices loaded and initial data processing completed.');

        // Khởi tạo connection status nếu có device được chọn
        if (currentDeviceId) {
            startConnectionCheck(currentDeviceId);
        }

        showNotification('Trang biểu đồ đã sẵn sàng!', 'success');

    } catch (error) {
        console.error('Error during initialization:', error);
        showNotification('Có lỗi xảy ra trong quá trình khởi tạo: ' + error.message, 'error');
    }
    console.log('=== DOMContentLoaded END ===');
});