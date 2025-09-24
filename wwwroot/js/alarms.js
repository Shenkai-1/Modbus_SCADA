class AlarmsManager {
    constructor() {
        this.alarms = [];
        this.init();
    }

    async init() {
        console.log('AlarmsManager: Initializing...');
        await this.loadActiveAlarms();
        this.setupAutoRefresh();
    }

    setupAutoRefresh() {
        // Auto refresh every 30 seconds
        setInterval(() => {
            this.loadActiveAlarms();
        }, 30000);
    }

    async loadActiveAlarms() {
        try {
            console.log('AlarmsManager: Loading active alarms...');
            
            const response = await fetch('/api/Alarm/active');
            if (!response.ok) {
                throw new Error(`Failed to load alarms: ${response.status}`);
            }

            this.alarms = await response.json();
            console.log('AlarmsManager: Loaded alarms:', this.alarms);
            this.renderAlarms();
        } catch (error) {
            console.error('AlarmsManager: Error loading alarms:', error);
            this.showErrorMessage('Lỗi khi tải cảnh báo: ' + error.message);
        }
    }

    renderAlarms() {
        const container = document.getElementById('alarms-container');
        if (!container) return;

        if (this.alarms.length === 0) {
            container.innerHTML = `
                <div class="text-center py-4">
                    <i class="fas fa-check-circle fa-3x text-success mb-3"></i>
                    <h5 class="text-success">Không có cảnh báo nào</h5>
                    <p class="text-muted">Tất cả hệ thống đang hoạt động bình thường</p>
                </div>
            `;
            return;
        }

        let html = `
            <div class="row">
                <div class="col-12">
                    <div class="alert alert-danger">
                        <i class="fas fa-exclamation-triangle me-2"></i>
                        <strong>${this.alarms.length} cảnh báo đang hoạt động</strong>
                    </div>
                </div>
            </div>
            <div class="row">
        `;

        this.alarms.forEach(alarm => {
            const alarmType = alarm.type === 'Low' ? 'danger' : 'warning';
            const alarmIcon = alarm.type === 'Low' ? 'arrow-down' : 'arrow-up';
            const threshold = alarm.type === 'Low' ? alarm.lowAlarm : alarm.highAlarm;
            
            html += `
                <div class="col-md-6 col-lg-4 mb-3">
                    <div class="card border-${alarmType} h-100">
                        <div class="card-header bg-${alarmType} text-white">
                            <div class="d-flex justify-content-between align-items-center">
                                <div>
                                    <i class="fas fa-${alarmIcon} me-2"></i>
                                    <strong>${this.escapeHtml(alarm.parameterName)}</strong>
                                </div>
                                <div class="btn-group btn-group-sm">
                                    <button class="btn btn-light btn-sm" onclick="acknowledgeAlarm(${alarm.id})">
                                        <i class="fas fa-check"></i>
                                    </button>
                                    <button class="btn btn-light btn-sm" onclick="clearAlarm(${alarm.id})">
                                        <i class="fas fa-times"></i>
                                    </button>
                                </div>
                            </div>
                        </div>
                        <div class="card-body">
                            <div class="row">
                                <div class="col-6">
                                    <small class="text-muted">Thiết bị</small>
                                    <div><strong>${this.escapeHtml(alarm.deviceName)}</strong></div>
                                </div>
                                <div class="col-6">
                                    <small class="text-muted">Giá trị hiện tại</small>
                                    <div class="alarm-value text-${alarmType}">
                                        <span class="unit-value">${alarm.currentValue.toFixed(2)}</span>
                                        <span class="unit-text">${alarm.parameterUnit || ''}</span>
                                    </div>
                                </div>
                            </div>
                            <div class="row mt-2">
                                <div class="col-6">
                                    <small class="text-muted">Ngưỡng ${alarm.type === 'Low' ? 'thấp' : 'cao'}</small>
                                    <div class="alarm-value">
                                        <span class="unit-value">${threshold.toFixed(2)}</span>
                                        <span class="unit-text">${alarm.parameterUnit || ''}</span>
                                    </div>
                                </div>
                                <div class="col-6">
                                    <small class="text-muted">Thời gian</small>
                                    <div><small>${new Date(alarm.createdAt).toLocaleString('vi-VN')}</small></div>
                                </div>
                            </div>
                            ${alarm.alarmMessage ? `
                                <div class="mt-2">
                                    <small class="text-muted">Tin nhắn</small>
                                    <div><em>${this.escapeHtml(alarm.alarmMessage)}</em></div>
                                </div>
                            ` : ''}
                        </div>
                    </div>
                </div>
            `;
        });

        html += '</div>';
        container.innerHTML = html;
    }

    async acknowledgeAlarm(alarmId) {
        try {
            const response = await fetch(`/api/Alarm/${alarmId}/acknowledge`, {
                method: 'POST'
            });

            if (!response.ok) {
                throw new Error(`Lỗi ${response.status}: ${await response.text()}`);
            }

            this.showSuccessMessage('Cảnh báo đã được xác nhận');
            await this.loadActiveAlarms();
        } catch (error) {
            console.error('AlarmsManager: Error acknowledging alarm:', error);
            this.showErrorMessage('Lỗi khi xác nhận cảnh báo: ' + error.message);
        }
    }

    async clearAlarm(alarmId) {
        try {
            const response = await fetch(`/api/Alarm/${alarmId}/clear`, {
                method: 'POST'
            });

            if (!response.ok) {
                throw new Error(`Lỗi ${response.status}: ${await response.text()}`);
            }

            this.showSuccessMessage('Cảnh báo đã được xóa');
            await this.loadActiveAlarms();
        } catch (error) {
            console.error('AlarmsManager: Error clearing alarm:', error);
            this.showErrorMessage('Lỗi khi xóa cảnh báo: ' + error.message);
        }
    }

    async loadAlarmHistory() {
        const fromDate = document.getElementById('fromDate')?.value;
        const toDate = document.getElementById('toDate')?.value;
        
        try {
            let url = '/api/Alarm/history';
            const params = new URLSearchParams();
            
            if (fromDate) params.append('fromDate', fromDate);
            if (toDate) params.append('toDate', toDate);
            
            if (params.toString()) {
                url += '?' + params.toString();
            }

            const response = await fetch(url);
            if (!response.ok) {
                throw new Error(`Failed to load alarm history: ${response.status}`);
            }

            const alarms = await response.json();
            this.renderAlarmHistory(alarms);
        } catch (error) {
            console.error('AlarmsManager: Error loading alarm history:', error);
            this.showErrorMessage('Lỗi khi tải lịch sử cảnh báo: ' + error.message);
        }
    }

    renderAlarmHistory(alarms) {
        const container = document.getElementById('alarm-history-container');
        if (!container) return;

        if (alarms.length === 0) {
            container.innerHTML = `
                <div class="text-center py-4">
                    <i class="fas fa-info-circle fa-3x text-muted mb-3"></i>
                    <h5 class="text-muted">Không có lịch sử cảnh báo</h5>
                </div>
            `;
            return;
        }

        let html = `
            <div class="table-responsive">
                <table class="table table-striped">
                    <thead>
                        <tr>
                            <th>Thời gian</th>
                            <th>Thiết bị</th>
                            <th>Tham số</th>
                            <th>Loại</th>
                            <th>Giá trị</th>
                            <th>Ngưỡng</th>
                            <th>Trạng thái</th>
                            <th>Thao tác</th>
                        </tr>
                    </thead>
                    <tbody>
        `;

        alarms.forEach(alarm => {
            const alarmType = alarm.type === 'Low' ? 'danger' : 'warning';
            const threshold = alarm.type === 'Low' ? alarm.lowAlarm : alarm.highAlarm;
            const statusBadge = alarm.status === 'Active' ? 'bg-danger' : 
                              alarm.status === 'Acknowledged' ? 'bg-warning' : 'bg-success';
            
            html += `
                <tr>
                    <td><small>${new Date(alarm.createdAt).toLocaleString('vi-VN')}</small></td>
                    <td>${this.escapeHtml(alarm.deviceName)}</td>
                    <td>${this.escapeHtml(alarm.parameterName)}</td>
                    <td><span class="badge bg-${alarmType}">${alarm.type}</span></td>
                    <td>
                        <span class="alarm-value text-${alarmType}">
                            <span class="unit-value">${alarm.currentValue.toFixed(2)}</span>
                            <span class="unit-text">${alarm.parameterUnit || ''}</span>
                        </span>
                    </td>
                    <td>
                        <span class="alarm-value">
                            <span class="unit-value">${threshold.toFixed(2)}</span>
                            <span class="unit-text">${alarm.parameterUnit || ''}</span>
                        </span>
                    </td>
                    <td><span class="badge ${statusBadge}">${alarm.status}</span></td>
                    <td>
                        ${alarm.status === 'Active' ? `
                            <button class="btn btn-sm btn-outline-warning me-1" onclick="acknowledgeAlarm(${alarm.id})">
                                <i class="fas fa-check"></i>
                            </button>
                            <button class="btn btn-sm btn-outline-success" onclick="clearAlarm(${alarm.id})">
                                <i class="fas fa-times"></i>
                            </button>
                        ` : '-'}
                    </td>
                </tr>
            `;
        });

        html += `
                    </tbody>
                </table>
            </div>
        `;

        container.innerHTML = html;
    }

    showSuccessMessage(message) {
        this.showMessage(message, 'success');
    }

    showErrorMessage(message) {
        this.showMessage(message, 'danger');
    }

    showMessage(message, type) {
        const alertDiv = document.createElement('div');
        alertDiv.className = `alert alert-${type} alert-dismissible fade show`;
        alertDiv.innerHTML = `
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        `;

        const container = document.getElementById('alarms-container');
        if (container) {
            container.insertBefore(alertDiv, container.firstChild);
        }

        // Auto-hide after 5 seconds
        setTimeout(() => {
            if (alertDiv.parentNode) {
                alertDiv.remove();
            }
        }, 5000);
    }

    escapeHtml(text) {
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }
}

// Global functions for onclick handlers
function refreshAlarms() {
    if (window.alarmsManager) {
        window.alarmsManager.loadActiveAlarms();
    }
}

function showAlarmHistory() {
    const modal = new bootstrap.Modal(document.getElementById('alarmHistoryModal'));
    modal.show();
}

function loadAlarmHistory() {
    if (window.alarmsManager) {
        window.alarmsManager.loadAlarmHistory();
    }
}

function acknowledgeAlarm(alarmId) {
    if (window.alarmsManager) {
        window.alarmsManager.acknowledgeAlarm(alarmId);
    }
}

function clearAlarm(alarmId) {
    if (window.alarmsManager) {
        window.alarmsManager.clearAlarm(alarmId);
    }
}

// Initialize when DOM is loaded
document.addEventListener('DOMContentLoaded', function() {
    console.log('DOM loaded, initializing AlarmsManager...');
    window.alarmsManager = new AlarmsManager();
}); 