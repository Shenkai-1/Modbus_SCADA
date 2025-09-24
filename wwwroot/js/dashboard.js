// Dashboard JavaScript for TNS_M5320
class DashboardManager {
    constructor() {
        this.allDevices = [];
        this.allAreas = [];
        this.isAdmin = false;
        this.loadingTimeout = null;
        this.currentFilter = '';
        
        this.init();
    }

    init() {
        console.log('Dashboard Manager initializing...');
        
        // Wait for DOM to be ready
        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', () => this.initializeAfterDOM());
        } else {
            this.initializeAfterDOM();
        }
    }

    initializeAfterDOM() {
        console.log('Dashboard loaded');
        
        // Get admin status from server-side
        const adminElement = document.querySelector('[data-is-admin]');
        if (adminElement) {
            this.isAdmin = adminElement.dataset.isAdmin === 'true';
        }
        console.log('isAdmin:', this.isAdmin);
        
        // Setup event listeners
        this.setupEventListeners();
        
        // Start loading data
        this.loadDashboardData();
    }

    setupEventListeners() {
        // Area filter change
        const areaFilter = document.getElementById('areaFilter');
        if (areaFilter) {
            areaFilter.addEventListener('change', () => this.filterDevicesByArea());
        }

        // Refresh button
        const refreshBtn = document.querySelector('[onclick="refreshDashboard()"]');
        if (refreshBtn) {
            refreshBtn.onclick = () => this.refreshDashboard();
        }

        // Clear filter button
        const clearBtn = document.querySelector('[onclick="clearFilter()"]');
        if (clearBtn) {
            clearBtn.onclick = () => this.clearFilter();
        }
    }

    // Main loading function - sequential loading
    async loadDashboardData() {
        console.log('Starting to load dashboard data sequentially...');
        this.showLoading();
        
        try {
            // Step 1: Load areas first
            console.log('Step 1: Loading areas...');
            this.allAreas = await this.loadAreas();
            console.log('Areas loaded successfully:', this.allAreas.length);
            
            // Update Area Filter
            this.updateAreaFilter();

            // Step 2: Load devices for each area sequentially
            console.log('Step 2: Loading devices for each area...');
            await this.loadDevicesForEachArea();
            
            // Step 3: Render the complete dashboard structure (devices will initially show "Đang kiểm tra...")
            console.log('Step 3: Rendering dashboard structure...');
            this.renderAreasGrid();
            
            // Step 4: Check device connections using the new single API call (for initial load)
            console.log('Step 4: Fetching all device connection statuses from /api/DeviceConnection/status for initial load...');
            await this.checkAllDeviceConnections(); // Call this on initial load
            
            // Final update of all statistics after ALL connection checks are done
            console.log('Step 5: All connection statuses processed. Updating final dashboard statistics...');
            this.updateStatistics(); 

            this.hideLoading();
            console.log('Dashboard loading completed successfully');
            
        } catch (error) {
            console.error('Error loading dashboard:', error);
            this.showError('Lỗi khi tải dữ liệu: ' + error.message);
            this.hideLoading();
        }
    }

    // Load areas from API
    async loadAreas() {
        console.log('Loading areas from API...');
        try {
            const response = await fetch('/api/Area', {
                method: 'GET',
                headers: {
                    'Accept': 'application/json',
                    'Content-Type': 'application/json'
                },
            });

            if (!response.ok) {
                throw new Error(`HTTP error! status: ${response.status}`);
            }

            const areas = await response.json();
            console.log(`Successfully loaded ${areas.length} areas`);
            return areas || [];
        } catch (error) {
            console.error('Error loading areas:', error);
            throw new Error('Không thể tải danh sách khu vực');
        }
    }

    // Load devices for each area sequentially
    async loadDevicesForEachArea() {
        this.allDevices = []; // Reset devices array
        let totalDevicesLoaded = 0;

        for (let i = 0; i < this.allAreas.length; i++) {
            const area = this.allAreas[i];
            console.log(`Loading devices for area ${i + 1}/${this.allAreas.length}: ${area.name}`);
            
            try {
                const devices = await this.loadDevicesForArea(area.id);
                console.log(`Loaded ${devices.length} devices for area: ${area.name}`);
                
                // Add areaId, areaName, and initialize isConnected status for each device
                devices.forEach(device => {
                    device.areaId = area.id;
                    device.areaName = area.name;
                    device.isConnected = null; // Initialize status as null (unknown)
                });
                
                this.allDevices.push(...devices);
                totalDevicesLoaded += devices.length;
                
                // Update progress message during device loading
                this.updateLoadingProgress(i + 1, this.allAreas.length, area.name);
                
            } catch (error) {
                console.error(`Error loading devices for area ${area.name}:`, error);
                // Continue with next area even if one fails
            }
        }

        console.log(`Total devices initialized in allDevices array: ${totalDevicesLoaded}`);
        return this.allDevices;
    }

    // Load devices for a specific area
    async loadDevicesForArea(areaId) {
        try {
            const response = await fetch(`/api/Devices/ByArea/${areaId}`, {
                method: 'GET',
                headers: {
                    'Accept': 'application/json',
                    'Content-Type': 'application/json'
                },
            });

            if (!response.ok) {
                throw new Error(`HTTP error! status: ${response.status}`);
            }

            const devices = await response.json();
            return devices || [];
        } catch (error) {
            console.error(`Error loading devices for area ${areaId}:`, error);
            return []; // Return empty array on error to continue
        }
    }

    // Update loading progress display
    updateLoadingProgress(current, total, areaName) {
        const progressElement = document.querySelector('#areasLoading .spinner-border + p');
        if (progressElement) {
            progressElement.textContent = `Đang tải khu vực ${current}/${total}: ${areaName}...`;
        }
    }

    // Update area filter dropdown
    updateAreaFilter() {
        const select = document.getElementById('areaFilter');
        if (!select) return;

        select.innerHTML = '<option value="">Tất cả khu vực</option>';
        
        this.allAreas.forEach(area => {
            const option = document.createElement('option');
            option.value = area.id;
            option.textContent = area.name;
            option.dataset.name = area.name;
            select.appendChild(option);
        });
    }

    // Render areas grid
    renderAreasGrid() {
        console.log('Rendering areas grid with', this.allAreas.length, 'areas');
        const grid = document.getElementById('areasGrid');
        if (!grid) return;

        grid.innerHTML = '';

        if (!this.allAreas || this.allAreas.length === 0) {
            grid.innerHTML = `
                <div class="col-12 text-center py-5">
                    <i class="fas fa-exclamation-circle fa-3x text-muted mb-3"></i>
                    <h4 class="text-muted">Không có khu vực nào</h4>
                    <p class="text-muted">Hãy thêm khu vực trong phần cấu hình</p>
                    ${this.isAdmin ? '<button class="btn btn-primary mt-3" onclick="dashboardManager.showAddAreaModal()"><i class="fas fa-plus me-2"></i>Thêm khu vực</button>' : ''}
                </div>
            `;
            return;
        }

        this.allAreas.forEach(area => {
            const areaDevices = this.allDevices.filter(d => d.areaId === area.id);
            const areaHtml = this.createAreaHtml(area, areaDevices);
            grid.insertAdjacentHTML('beforeend', areaHtml);
        });

        console.log('Areas grid rendered successfully');
    }

    // Create HTML for area card
    createAreaHtml(area, devices) {
        return `
            <div class="col-12 mb-4 area-section" data-area="${area.name}" data-area-id="${area.id}">
                <div class="card area-card">
                    <div class="card-header">
                        <div class="d-flex justify-content-between align-items-center">
                            <div class="d-flex align-items-center">
                                <button class="btn btn-outline-secondary btn-sm me-2" type="button" data-bs-toggle="collapse" data-bs-target="#areaDevices-${area.id}" aria-expanded="true">
                                    <i class="fas fa-chevron-down" id="chevron-${area.id}"></i>
                                </button>
                                <h5 class="card-title mb-0">
                                    <i class="fas fa-map-marker-alt me-2"></i>
                                    ${area.name}
                                </h5>
                            </div>
                            <div class="d-flex align-items-center gap-2">
                                <span class="badge bg-primary">${devices.length} thiết bị</span>
                                ${this.isAdmin ? `
                                    <button class="btn btn-success btn-sm" onclick="dashboardManager.showAddDeviceModal(${area.id}, '${area.name}')" title="Thêm thiết bị">
                                        <i class="fas fa-plus"></i>
                                    </button>
                                    <div class="dropdown">
                                        <button class="btn btn-outline-secondary btn-sm" type="button" data-bs-toggle="dropdown">
                                            <i class="fas fa-ellipsis-v"></i>
                                        </button>
                                        <ul class="dropdown-menu">
                                            <li><button class="dropdown-item" onclick="dashboardManager.editArea(${area.id}, '${area.name}', '${area.description || ''}')">
                                                <i class="fas fa-edit me-2"></i>Chỉnh sửa
                                            </button></li>
                                            <li><button class="dropdown-item text-danger" onclick="dashboardManager.deleteArea(${area.id}, '${area.name}')">
                                                <i class="fas fa-trash me-2"></i>Xóa
                                            </button></li>
                                        </ul>
                                    </div>
                                ` : ''}
                            </div>
                        </div>
                    </div>
                    <div class="collapse show" id="areaDevices-${area.id}">
                        <div class="card-body p-0">
                            ${this.renderDevicesTable(devices)}
                        </div>
                    </div>
                </div>
            </div>
        `;
    }

    // Render devices table
    renderDevicesTable(devices) {
        if (!devices || devices.length === 0) {
            return '<div class="text-center py-3 text-muted">Không có thiết bị nào trong khu vực này</div>';
        }

        let tableHtml = `
            <div class="table-responsive">
                <table class="table table-hover mb-0">
                    <thead class="table-light">
                        <tr>
                            <th>Tên thiết bị</th>
                            <th>Địa chỉ IP</th>
                            <th>Cổng</th>
                            <th>Trạng thái</th>
                            <th>Thao tác</th>
                        </tr>
                    </thead>
                    <tbody>
        `;

        devices.forEach(device => {
            // Initial state for all devices in the table will be "Đang kiểm tra..."
            tableHtml += `
                <tr data-device-id="${device.id}">
                    <td>
                        <div class="d-flex align-items-center">
                            <i class="fas fa-microchip me-2 text-primary"></i>
                            <strong>${device.name}</strong>
                        </div>
                    </td>
                    <td>${device.ipAddress}</td>
                    <td>${device.port}</td>
                    <td>
                        <span class="badge bg-secondary" id="status-${device.id}">
                            <i class="fas fa-spinner fa-spin me-1"></i>
                            Đang kiểm tra...
                        </span>
                    </td>
                    <td>
                        <div class="btn-group btn-group-sm">
                            <button class="btn btn-outline-info btn-sm" onclick="dashboardManager.viewDevice(${device.id})" title="Xem chi tiết">
                                <i class="fas fa-eye"></i>
                            </button>
                            <button class="btn btn-outline-success btn-sm" onclick="dashboardManager.checkSingleDeviceConnection(${device.id})" title="Kiểm tra kết nối">
                                <i class="fas fa-plug"></i>
                            </button>
                            ${this.isAdmin ? `
                            <button class="btn btn-outline-warning btn-sm" onclick="dashboardManager.editDevice(${device.id})" title="Chỉnh sửa">
                                <i class="fas fa-bar-chart"></i>
                            </button>
                            <button class="btn btn-outline-danger btn-sm" onclick="dashboardManager.deleteDevice(${device.id}, '${device.name}')" title="Xóa">
                                <i class="fas fa-trash"></i>
                            </button>
                            ` : ''}
                        </div>
                    </td>
                </tr>
            `;
        });

        tableHtml += `
                    </tbody>
                </table>
            </div>
        `;

        return tableHtml;
    }

    // Function to check ALL device connections (used on initial load/refresh)
    async checkAllDeviceConnections() {
        console.log('Fetching all device connection statuses from /api/DeviceConnection/status...');
        
        // Optionally reset all UI statuses to "Đang kiểm tra..." before fetching new data
        // This is primarily for the initial load; single checks will handle their own UI.
        this.allDevices.forEach(device => {
            const statusElement = document.getElementById(`status-${device.id}`);
            if (statusElement && device.isConnected === null) { // Only set to 'checking' if not already known
                statusElement.className = 'badge bg-secondary';
                statusElement.innerHTML = '<i class="fas fa-spinner fa-spin me-1"></i> Đang kiểm tra...';
            }
        });
        
        try {
            const response = await fetch(`/api/DeviceConnection/status`, { // Call the single API endpoint
                method: 'GET',
                headers: {
                    'Accept': 'application/json'
                }
            });

            if (!response.ok) {
                const errorText = await response.text();
                throw new Error(`HTTP error! Status: ${response.status}. Message: ${errorText || 'Unknown error'}`);
            }

            const allStatuses = await response.json(); // Get the array of all statuses
            console.log('Received all device statuses for initial load:', allStatuses);

            // Create a map for quick lookup of statuses by deviceId
            const statusMap = new Map();
            allStatuses.forEach(s => statusMap.set(s.deviceId, s));

            // Iterate through this.allDevices and update their status based on the map
            this.allDevices.forEach(device => {
                const statusData = statusMap.get(device.id);
                const statusElement = document.getElementById(`status-${device.id}`);

                if (statusData) {
                    const isConnected = statusData.isConnected;
                    const errorMessage = statusData.errorMessage;

                    device.isConnected = isConnected; // Update the internal state

                    if (statusElement) {
                        if (isConnected) {
                            statusElement.className = 'badge bg-success';
                            statusElement.innerHTML = '<i class="fas fa-check-circle me-1"></i> Đã kết nối';
                        } else {
                            statusElement.className = 'badge bg-danger';
                            const displayMessage = (errorMessage && errorMessage !== "null" && errorMessage !== "") ? ` (${errorMessage})` : '';
                            statusElement.innerHTML = `<i class="fas fa-times-circle me-1"></i> Chưa kết nối${displayMessage}`;
                        }
                    }
                } else {
                    device.isConnected = false; // Assume offline if status not found in response
                    if (statusElement) {
                        statusElement.className = 'badge bg-warning'; // Use warning for "status not found"
                        statusElement.innerHTML = '<i class="fas fa-question-circle me-1"></i> Trạng thái không xác định';
                    }
                    console.warn(`Device ID ${device.id} found in local list but not in initial API response.`);
                }
            });
            console.log('All device UIs and internal states updated based on /api/DeviceConnection/status.');

        } catch (error) {
            console.error('CRITICAL ERROR fetching all device connection statuses:', error);
            // If the overall status API fails completely, mark all devices as "Lỗi tải trạng thái"
            this.allDevices.forEach(device => {
                device.isConnected = false; // Assume offline if we can't get status
                const statusElement = document.getElementById(`status-${device.id}`);
                if (statusElement) {
                    statusElement.className = 'badge bg-danger';
                    statusElement.innerHTML = '<i class="fas fa-exclamation-circle me-1"></i> Lỗi tải trạng thái';
                }
            });
            throw new Error('Không thể tải trạng thái kết nối của tất cả thiết bị: ' + error.message);
        } finally {
            this.updateStatistics(); 
        }
    }

    // NEW FUNCTION: Check a single device connection (used when plug button is clicked)
    async checkSingleDeviceConnection(deviceId) {
        console.log(`Checking single device connection for ID: ${deviceId} using /api/DeviceConnection/status/{id}`);
        const statusElement = document.getElementById(`status-${deviceId}`);
        const deviceInArray = this.allDevices.find(d => d.id === deviceId);

        if (statusElement) {
            statusElement.className = 'badge bg-secondary';
            statusElement.innerHTML = '<i class="fas fa-spinner fa-spin me-1"></i> Đang kiểm tra...';
        }

        try {
            // Call the specific API endpoint for a single device
            const response = await fetch(`/api/DeviceConnection/status/${deviceId}`, {
                method: 'GET',
                headers: {
                    'Accept': 'application/json'
                }
            });

            if (!response.ok) {
                const errorText = await response.text();
                throw new Error(`HTTP error! Status: ${response.status}. Message: ${errorText || 'Unknown error'}`);
            }

            const statusData = await response.json(); // Should be a single object
            console.log(`Received status for device ${deviceId}:`, statusData);

            if (deviceInArray) {
                deviceInArray.isConnected = statusData.isConnected; // Update internal state
            }

            if (statusElement) {
                if (statusData.isConnected) {
                    statusElement.className = 'badge bg-success';
                    statusElement.innerHTML = '<i class="fas fa-check-circle me-1"></i> Đã kết nối';
                } else {
                    statusElement.className = 'badge bg-danger';
                    const displayMessage = (statusData.errorMessage && statusData.errorMessage !== "null" && statusData.errorMessage !== "") ? ` (${statusData.errorMessage})` : '';
                    statusElement.innerHTML = `<i class="fas fa-times-circle me-1"></i> Chưa kết nối${displayMessage}`;
                }
            } else {
                console.warn(`Status element for device ID ${deviceId} not found in DOM for single check.`);
            }

        } catch (error) {
            console.error(`Error checking connection for device ${deviceId}:`, error);
            if (deviceInArray) {
                deviceInArray.isConnected = false; // Mark as offline on error
            }
            if (statusElement) {
                statusElement.className = 'badge bg-danger';
                statusElement.innerHTML = '<i class="fas fa-exclamation-circle me-1"></i> Lỗi kiểm tra';
            }
        } finally {
            // Always update global statistics after a single check
            this.updateStatistics();
        }
    }

    // Update main statistics (Total Areas, Total Devices)
    updateStatistics() {
        const totalAreasElement = document.getElementById('totalAreas');
        const totalDevicesElement = document.getElementById('totalDevices');
        
        if (totalAreasElement) {
            totalAreasElement.textContent = this.allAreas.length;
        }
        
        if (totalDevicesElement) {
            // totalDevices should reflect all devices loaded, regardless of connection status
            totalDevicesElement.textContent = this.allDevices.length;
        }
        
        // This will update Connected/Offline based on the current state of this.allDevices
        this.updateConnectionStatistics(); 
    }

    // Update connection statistics (Connected, Offline)
    updateConnectionStatistics() {
        // Only proceed if allDevices has been populated
        if (!this.allDevices || this.allDevices.length === 0) {
            document.getElementById('connectedDevices').textContent = 0;
            document.getElementById('offlineDevices').textContent = 0;
            console.log('No devices to update statistics for.');
            return;
        }

        // Filter and count directly from the allDevices array
        const connectedDevicesCount = this.allDevices.filter(d => d.isConnected === true).length;
        // isConnected === false will count explicitly offline devices.
        // isConnected === null or undefined will NOT be counted as offline here, implying 'unknown' or 'not checked yet'.
        const offlineDevicesCount = this.allDevices.filter(d => d.isConnected === false).length; 
        
        const connectedElement = document.getElementById('connectedDevices');
        const offlineElement = document.getElementById('offlineDevices');
        
        if (connectedElement) {
            connectedElement.textContent = connectedDevicesCount;
        }
        
        if (offlineElement) {
            offlineElement.textContent = offlineDevicesCount;
        }
        console.log(`Dashboard statistics updated: Total: ${this.allDevices.length}, Connected: ${connectedDevicesCount}, Offline: ${offlineDevicesCount}`);
    }

    // Filter devices by area
    filterDevicesByArea() {
        const selectedAreaId = document.getElementById('areaFilter')?.value;
        this.currentFilter = selectedAreaId;
        
        const areaSections = document.querySelectorAll('.area-section');
        const emptyState = document.getElementById('emptyState');
        
        let hasVisibleAreas = false;
        areaSections.forEach(section => {
            if (!selectedAreaId || section.dataset.areaId === selectedAreaId) {
                section.style.display = 'block';
                hasVisibleAreas = true;
            } else {
                section.style.display = 'none';
            }
        });
        
        if (emptyState) {
            emptyState.style.display = hasVisibleAreas ? 'none' : 'block';
        }
    }

    // Clear filter
    clearFilter() {
        const areaFilter = document.getElementById('areaFilter');
        if (areaFilter) {
            areaFilter.value = '';
            this.filterDevicesByArea();
        }
    }

    // Refresh dashboard
    refreshDashboard() {
        console.log('Refreshing dashboard...');
        this.loadDashboardData();
    }

    // Loading states
    showLoading() {
        const loadingElement = document.getElementById('areasLoading');
        const gridElement = document.getElementById('areasGrid');
        
        if (loadingElement) loadingElement.style.display = 'block';
        if (gridElement) gridElement.innerHTML = '';
        const emptyState = document.getElementById('emptyState');
        if (emptyState) emptyState.style.display = 'none'; // Hide empty state while loading
    }

    hideLoading() {
        const loadingElement = document.getElementById('areasLoading');
        if (loadingElement) loadingElement.style.display = 'none';
    }

    showError(message) {
        const gridElement = document.getElementById('areasGrid');
        if (gridElement) {
            gridElement.innerHTML = `
                <div class="col-12 text-center py-5">
                    <i class="fas fa-exclamation-triangle fa-3x text-danger mb-3"></i>
                    <h4 class="text-danger">Lỗi tải dữ liệu</h4>
                    <p class="text-muted">${message}</p>
                    <button class="btn btn-primary" onclick="dashboardManager.refreshDashboard()">
                        <i class="fas fa-sync-alt me-2"></i>Thử lại
                    </button>
                </div>
            `;
        }
        const emptyState = document.getElementById('emptyState');
        if (emptyState) emptyState.style.display = 'none'; // Ensure empty state is hidden on error
    }

    // Navigation functions
    viewDevice(deviceId) {
        window.location.href = `/Device?deviceId=${deviceId}`;
    }

    editDevice(deviceId) {
        // Chuyển sang DeviceChart page với deviceId được chọn
        window.location.href = `/DeviceChart?deviceId=${deviceId}`;
    }

    // Area management functions (for Admin)
    showAddAreaModal() {
        document.getElementById('addAreaForm')?.reset();
        const modal = new bootstrap.Modal(document.getElementById('addAreaModal'));
        modal.show();
    }

    async saveArea() {
        const name = document.getElementById('areaName')?.value.trim();
        const description = document.getElementById('areaDescription')?.value.trim();

        if (!name) {
            alert('Vui lòng nhập tên khu vực');
            return;
        }

        try {
            const response = await fetch('/api/Area', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    name: name,
                    description: description
                })
            });

            if (response.ok) {
                alert('Thêm khu vực thành công!');
                const modal = bootstrap.Modal.getInstance(document.getElementById('addAreaModal'));
                modal.hide();
                this.refreshDashboard();
            } else {
                // Handle both JSON and text error responses
                let errorMessage = 'Lỗi khi thêm khu vực';
                const contentType = response.headers.get('content-type');
                
                if (contentType && contentType.includes('application/json')) {
                    try {
                        const error = await response.json();
                        errorMessage = error.message || error.title || errorMessage;
                    } catch (parseError) {
                        console.error('Error parsing JSON response:', parseError);
                        errorMessage = `Lỗi ${response.status}: ${response.statusText}`;
                    }
                } else {
                    // Handle text/plain response
                    try {
                        const errorText = await response.text();
                        errorMessage = errorText || errorMessage;
                    } catch (parseError) {
                        console.error('Error parsing text response:', parseError);
                        errorMessage = `Lỗi ${response.status}: ${response.statusText}`;
                    }
                }
                
                alert(errorMessage);
                return; // Return here to prevent falling into catch block
            }
        } catch (error) {
            console.error('Error saving area:', error);
            alert('Lỗi khi thêm khu vực');
        }
    }

    editArea(id, name, description) {
        document.getElementById('editAreaId').value = id;
        document.getElementById('editAreaName').value = name;
        document.getElementById('editAreaDescription').value = description;
        
        const modal = new bootstrap.Modal(document.getElementById('editAreaModal'));
        modal.show();
    }

    async updateArea() {
        const id = document.getElementById('editAreaId')?.value;
        const name = document.getElementById('editAreaName')?.value.trim();
        const description = document.getElementById('editAreaDescription')?.value.trim();

        if (!name) {
            alert('Vui lòng nhập tên khu vực');
            return;
        }

        try {
            const response = await fetch(`/api/Area/${id}`, {
                method: 'PUT',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    name: name,
                    description: description,
                    isActive: true // Assuming areas are always active after creation/update
                })
            });

            if (response.ok) {
                alert('Cập nhật khu vực thành công!');
                const modal = bootstrap.Modal.getInstance(document.getElementById('editAreaModal'));
                modal.hide();
                this.refreshDashboard();
            } else {
                // Handle both JSON and text error responses
                let errorMessage = 'Lỗi khi cập nhật khu vực';
                const contentType = response.headers.get('content-type');
                
                if (contentType && contentType.includes('application/json')) {
                    try {
                        const error = await response.json();
                        errorMessage = error.message || error.title || errorMessage;
                    } catch (parseError) {
                        console.error('Error parsing JSON response:', parseError);
                        errorMessage = `Lỗi ${response.status}: ${response.statusText}`;
                    }
                } else {
                    // Handle text/plain response
                    try {
                        const errorText = await response.text();
                        errorMessage = errorText || errorMessage;
                    } catch (parseError) {
                        console.error('Error parsing text response:', parseError);
                        errorMessage = `Lỗi ${response.status}: ${response.statusText}`;
                    }
                }
                
                alert(errorMessage);
                return; // Return here to prevent falling into catch block
            }
        } catch (error) {
            console.error('Error updating area:', error);
            alert('Lỗi khi cập nhật khu vực');
        }
    }

    async deleteArea(id, name) {
        if (!confirm(`Bạn có chắc muốn xóa khu vực "${name}"? Thao tác này sẽ xóa tất cả thiết bị trong khu vực!`)) {
            return;
        }

        try {
            const response = await fetch(`/api/Area/${id}`, {
                method: 'DELETE'
            });

            if (response.ok) {
                alert('Xóa khu vực thành công!');
                this.refreshDashboard();
            } else {
                // Handle both JSON and text error responses
                let errorMessage = 'Lỗi khi xóa khu vực';
                const contentType = response.headers.get('content-type');
                
                if (contentType && contentType.includes('application/json')) {
                    try {
                        const error = await response.json();
                        errorMessage = error.message || error.title || errorMessage;
                    } catch (parseError) {
                        console.error('Error parsing JSON response:', parseError);
                        errorMessage = `Lỗi ${response.status}: ${response.statusText}`;
                    }
                } else {
                    // Handle text/plain response
                    try {
                        const errorText = await response.text();
                        errorMessage = errorText || errorMessage;
                    } catch (parseError) {
                        console.error('Error parsing text response:', parseError);
                        errorMessage = `Lỗi ${response.status}: ${response.statusText}`;
                    }
                }
                
                alert(errorMessage);
                return; // Return here to prevent falling into catch block
            }
        } catch (error) {
            console.error('Error deleting area:', error);
            alert('Lỗi khi xóa khu vực');
        }
    }

    // Device management functions (for Admin)
    showAddDeviceModal(areaId, areaName) {
        document.getElementById('addDeviceForm')?.reset();
        document.getElementById('deviceAreaId').value = areaId;
        document.getElementById('deviceAreaName').value = areaName;
        
        const modal = new bootstrap.Modal(document.getElementById('addDeviceModal'));
        modal.show();
    }

    async saveDevice() {
        const areaId = document.getElementById('deviceAreaId')?.value;
        const name = document.getElementById('deviceName')?.value.trim();
        const ipAddress = document.getElementById('deviceIp')?.value.trim();
        const port = document.getElementById('devicePort')?.value;
        const slaveId = document.getElementById('deviceSlaveId')?.value;
        const timeout = document.getElementById('deviceTimeout')?.value;
        const description = document.getElementById('deviceDescription')?.value.trim();

        if (!name || !ipAddress) {
            alert('Vui lòng nhập tên thiết bị và địa chỉ IP');
            return;
        }

        // Validate IP address (fixed regex)
        const ipRegex = /^(?:(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\.){3}(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)$/;
        if (!ipRegex.test(ipAddress)) {
            alert('Địa chỉ IP không hợp lệ');
            return;
        }

        try {
            const response = await fetch('/api/Devices', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    name: name,
                    ipAddress: ipAddress,
                    port: parseInt(port),
                    slaveId: parseInt(slaveId),
                    timeout: parseInt(timeout),
                    description: description,
                    areaId: parseInt(areaId)
                })
            });

            if (response.ok) {
                alert('Thêm thiết bị thành công!');
                const modal = bootstrap.Modal.getInstance(document.getElementById('addDeviceModal'));
                modal.hide();
                this.refreshDashboard();
            } else {
                // Handle both JSON and text error responses
                let errorMessage = 'Lỗi khi thêm thiết bị';
                const contentType = response.headers.get('content-type');
                
                if (contentType && contentType.includes('application/json')) {
                    try {
                        const error = await response.json();
                        errorMessage = error.message || error.title || errorMessage;
                    } catch (parseError) {
                        console.error('Error parsing JSON response:', parseError);
                        errorMessage = `Lỗi ${response.status}: ${response.statusText}`;
                    }
                } else {
                    // Handle text/plain response
                    try {
                        const errorText = await response.text();
                        errorMessage = errorText || errorMessage;
                    } catch (parseError) {
                        console.error('Error parsing text response:', parseError);
                        errorMessage = `Lỗi ${response.status}: ${response.statusText}`;
                    }
                }
                
                alert(errorMessage);
                return; // Return here to prevent falling into catch block
            }
        } catch (error) {
            console.error('Error saving device:', error);
            alert('Lỗi khi thêm thiết bị: ' + error.message);
        }
    }

    async deleteDevice(deviceId, deviceName) {
        if (!confirm(`Bạn có chắc muốn xóa thiết bị "${deviceName}"?`)) {
            return;
        }

        try {
            const response = await fetch(`/api/Devices/${deviceId}`, {
                method: 'DELETE'
            });

            if (response.ok) {
                alert('Xóa thiết bị thành công!');
                this.refreshDashboard();
            } else {
                // Handle both JSON and text error responses
                let errorMessage = 'Lỗi khi xóa thiết bị';
                const contentType = response.headers.get('content-type');
                
                if (contentType && contentType.includes('application/json')) {
                    try {
                        const error = await response.json();
                        errorMessage = error.message || error.title || errorMessage;
                    } catch (parseError) {
                        console.error('Error parsing JSON response:', parseError);
                        errorMessage = `Lỗi ${response.status}: ${response.statusText}`;
                    }
                } else {
                    // Handle text/plain response
                    try {
                        const errorText = await response.text();
                        errorMessage = errorText || errorMessage;
                    } catch (parseError) {
                        console.error('Error parsing text response:', parseError);
                        errorMessage = `Lỗi ${response.status}: ${response.statusText}`;
                    }
                }
                
                alert(errorMessage);
                return; // Return here to prevent falling into catch block
            }
        } catch (error) {
            console.error('Error deleting device:', error);
            alert('Lỗi khi xóa thiết bị');
        }
    }
}

// Global functions for backward compatibility (ensure these are available globally if referenced in HTML)
window.dashboardManager = null;

window.refreshDashboard = function() {
    if (window.dashboardManager) {
        window.dashboardManager.refreshDashboard();
    }
};

window.clearFilter = function() {
    if (window.dashboardManager) {
        window.dashboardManager.clearFilter();
    }
};

// Initialize dashboard when DOM is loaded
document.addEventListener('DOMContentLoaded', function() {
    console.log('Initializing Dashboard Manager...');
    window.dashboardManager = new DashboardManager();
});