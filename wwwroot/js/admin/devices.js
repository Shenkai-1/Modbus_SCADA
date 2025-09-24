// Admin Devices Management - JavaScript API Integration
class DevicesManager {
    constructor() {
        this.devices = [];
        this.areas = [];
        this.init();
    }

    async init() {
        console.log('DevicesManager: Initializing...');
        await this.loadAreas();
        await this.loadDevices();
        this.setupEventListeners();
        this.populateAreaSelects();
    }

    setupEventListeners() {
        // Add Device Form
        const addForm = document.getElementById('addDeviceForm');
        if (addForm) {
            addForm.addEventListener('submit', (e) => this.handleAddDevice(e));
        }

        // Edit Device Form
        const editForm = document.getElementById('editDeviceForm');
        if (editForm) {
            editForm.addEventListener('submit', (e) => this.handleEditDevice(e));
        }

        // Delete Device Form
        const deleteForm = document.getElementById('deleteDeviceForm');
        if (deleteForm) {
            deleteForm.addEventListener('submit', (e) => this.handleDeleteDevice(e));
        }
    }

    async loadDevices() {
        try {
            console.log('DevicesManager: Loading devices...');
            this.showLoadingState('devices-table-body', 'Đang tải thiết bị...');

            const response = await fetch('/api/devices');
            if (!response.ok) {
                throw new Error(`Failed to load devices: ${response.status}`);
            }

            this.devices = await response.json();
            console.log('DevicesManager: Loaded devices:', this.devices);
            this.renderDevicesTable();
        } catch (error) {
            console.error('DevicesManager: Error loading devices:', error);
            this.showErrorMessage('Lỗi khi tải danh sách thiết bị: ' + error.message);
            this.showEmptyState('devices-table-body', 'Lỗi khi tải dữ liệu thiết bị');
        }
    }

    async loadAreas() {
        try {
            console.log('DevicesManager: Loading areas...');
            const response = await fetch('/api/area');
            if (!response.ok) {
                throw new Error(`Failed to load areas: ${response.status}`);
            }

            this.areas = await response.json();
            console.log('DevicesManager: Loaded areas:', this.areas);
        } catch (error) {
            console.error('DevicesManager: Error loading areas:', error);
            this.areas = [];
        }
    }

    populateAreaSelects() {
        const selects = document.querySelectorAll('#addDeviceAreaId, #editDeviceAreaId');
        selects.forEach(select => {
            // Clear existing options except the first one
            while (select.children.length > 1) {
                select.removeChild(select.lastChild);
            }

            // Add area options
            this.areas.forEach(area => {
                const option = document.createElement('option');
                option.value = area.id;
                option.textContent = area.name;
                select.appendChild(option);
            });
        });
    }

    renderDevicesTable() {
        const tbody = document.getElementById('devices-table-body');
        if (!tbody) {
            console.error('DevicesManager: devices-table-body not found');
            return;
        }

        if (this.devices.length === 0) {
            this.showEmptyState('devices-table-body', 
                '<i class="fas fa-microchip fa-3x text-muted mb-3"></i>' +
                '<h5 class="text-muted">Chưa có thiết bị nào</h5>' +
                '<p class="text-muted">Bấm "Thêm thiết bị" để tạo thiết bị đầu tiên</p>'
            );
            return;
        }

        tbody.innerHTML = '';
        this.devices.forEach(device => {
            const row = this.createDeviceRow(device);
            tbody.appendChild(row);
        });
    }

    createDeviceRow(device) {
        const tr = document.createElement('tr');
        
        const areaName = device.areaName || '-';
        const statusBadge = device.isActive 
            ? '<span class="badge bg-success">Hoạt động</span>'
            : '<span class="badge bg-secondary">Không hoạt động</span>';
        
        const createdAt = new Date(device.createdAt).toLocaleDateString('vi-VN', {
            day: '2-digit',
            month: '2-digit',
            year: 'numeric',
            hour: '2-digit',
            minute: '2-digit'
        });

        tr.innerHTML = `
            <td>${device.id}</td>
            <td>
                <strong>${this.escapeHtml(device.name)}</strong>
                ${device.description ? `<br><small class="text-muted">${this.escapeHtml(device.description)}</small>` : ''}
            </td>
            <td><code>${this.escapeHtml(device.ipAddress)}</code></td>
            <td>${device.port}</td>
            <td>${device.slaveId}</td>
            <td><span class="badge bg-info">${device.protocol}</span></td>
            <td>
                ${device.areaName ? `<span class="badge bg-secondary">${this.escapeHtml(device.areaName)}</span>` : '<span class="text-muted">-</span>'}
            </td>
            <td>${statusBadge}</td>
            <td>${createdAt}</td>
            <td>
                <div class="btn-group btn-group-sm" role="group">
                    <button class="btn btn-outline-primary edit-device-btn" 
                            data-device-id="${device.id}"
                            title="Chỉnh sửa">
                        <i class="fas fa-edit"></i>
                    </button>
                    <button class="btn btn-outline-danger delete-device-btn" 
                            data-device-id="${device.id}"
                            title="Xóa">
                        <i class="fas fa-trash"></i>
                    </button>
                </div>
            </td>
        `;

        // Add event listeners for edit and delete buttons
        const editBtn = tr.querySelector('.edit-device-btn');
        const deleteBtn = tr.querySelector('.delete-device-btn');

        if (editBtn) {
            editBtn.addEventListener('click', () => this.showEditModal(device));
        }

        if (deleteBtn) {
            deleteBtn.addEventListener('click', () => this.showDeleteModal(device));
        }

        return tr;
    }

    async handleAddDevice(event) {
        event.preventDefault();
        
        const submitBtn = event.target.querySelector('button[type="submit"]');
        const originalText = submitBtn.innerHTML;
        
        try {
            this.setButtonLoading(submitBtn, '<i class="fas fa-spinner fa-spin me-1"></i>Đang lưu...');

            const formData = new FormData(event.target);
            const deviceData = {
                name: formData.get('name'),
                ipAddress: formData.get('ipAddress'),
                port: parseInt(formData.get('port')),
                slaveId: parseInt(formData.get('slaveId')),
                protocol: formData.get('protocol'),
                description: formData.get('description') || null,
                isActive: formData.has('isActive'),
                areaId: formData.get('areaId') ? parseInt(formData.get('areaId')) : null
            };

            console.log('DevicesManager: Adding device:', deviceData);

            const response = await fetch('/api/devices', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify(deviceData)
            });

            if (!response.ok) {
                const errorData = await response.text();
                throw new Error(`Lỗi ${response.status}: ${errorData}`);
            }

            const newDevice = await response.json();
            console.log('DevicesManager: Device added successfully:', newDevice);

            // Close modal and refresh data
            const modal = bootstrap.Modal.getInstance(document.getElementById('addDeviceModal'));
            modal.hide();
            
            event.target.reset();
            await this.loadDevices();
            this.showSuccessMessage('Thêm thiết bị thành công!');

        } catch (error) {
            console.error('DevicesManager: Error adding device:', error);
            this.showErrorMessage('Lỗi khi thêm thiết bị: ' + error.message);
        } finally {
            this.setButtonLoading(submitBtn, originalText);
        }
    }

    async handleEditDevice(event) {
        event.preventDefault();
        
        const submitBtn = event.target.querySelector('button[type="submit"]');
        const originalText = submitBtn.innerHTML;
        
        try {
            this.setButtonLoading(submitBtn, '<i class="fas fa-spinner fa-spin me-1"></i>Đang cập nhật...');

            const formData = new FormData(event.target);
            const deviceId = parseInt(formData.get('id'));
            const deviceData = {
                name: formData.get('name'),
                ipAddress: formData.get('ipAddress'),
                port: parseInt(formData.get('port')),
                slaveId: parseInt(formData.get('slaveId')),
                protocol: formData.get('protocol'),
                description: formData.get('description') || null,
                isActive: formData.has('isActive'),
                areaId: formData.get('areaId') ? parseInt(formData.get('areaId')) : null
            };

            console.log('DevicesManager: Updating device:', deviceId, deviceData);

            const response = await fetch(`/api/devices/${deviceId}`, {
                method: 'PUT',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify(deviceData)
            });

            if (!response.ok) {
                const errorData = await response.text();
                throw new Error(`Lỗi ${response.status}: ${errorData}`);
            }

            console.log('DevicesManager: Device updated successfully');

            // Close modal and refresh data
            const modal = bootstrap.Modal.getInstance(document.getElementById('editDeviceModal'));
            modal.hide();
            
            await this.loadDevices();
            this.showSuccessMessage('Cập nhật thiết bị thành công!');

        } catch (error) {
            console.error('DevicesManager: Error updating device:', error);
            this.showErrorMessage('Lỗi khi cập nhật thiết bị: ' + error.message);
        } finally {
            this.setButtonLoading(submitBtn, originalText);
        }
    }

    async handleDeleteDevice(event) {
        event.preventDefault();
        
        const submitBtn = event.target.querySelector('button[type="submit"]');
        const originalText = submitBtn.innerHTML;
        
        try {
            this.setButtonLoading(submitBtn, '<i class="fas fa-spinner fa-spin me-1"></i>Đang xóa...');

            const formData = new FormData(event.target);
            const deviceId = parseInt(formData.get('id'));

            console.log('DevicesManager: Deleting device:', deviceId);

            const response = await fetch(`/api/devices/${deviceId}`, {
                method: 'DELETE'
            });

            if (!response.ok) {
                const errorData = await response.text();
                throw new Error(`Lỗi ${response.status}: ${errorData}`);
            }

            console.log('DevicesManager: Device deleted successfully');

            // Close modal and refresh data
            const modal = bootstrap.Modal.getInstance(document.getElementById('deleteDeviceModal'));
            modal.hide();
            
            await this.loadDevices();
            this.showSuccessMessage('Xóa thiết bị thành công!');

        } catch (error) {
            console.error('DevicesManager: Error deleting device:', error);
            this.showErrorMessage('Lỗi khi xóa thiết bị: ' + error.message);
        } finally {
            this.setButtonLoading(submitBtn, originalText);
        }
    }

    showEditModal(device) {
        // Populate edit form
        document.getElementById('editDeviceId').value = device.id;
        document.getElementById('editDeviceName').value = device.name;
        document.getElementById('editDeviceIpAddress').value = device.ipAddress;
        document.getElementById('editDevicePort').value = device.port;
        document.getElementById('editDeviceSlaveId').value = device.slaveId;
        document.getElementById('editDeviceProtocol').value = device.protocol;
        document.getElementById('editDeviceAreaId').value = device.areaId || '';
        document.getElementById('editDeviceDescription').value = device.description || '';
        document.getElementById('editDeviceIsActive').checked = device.isActive;

        // Show modal
        const modal = new bootstrap.Modal(document.getElementById('editDeviceModal'));
        modal.show();
    }

    showDeleteModal(device) {
        // Populate delete form
        document.getElementById('deleteDeviceId').value = device.id;
        document.getElementById('deleteDeviceName').textContent = device.name;

        // Show modal
        const modal = new bootstrap.Modal(document.getElementById('deleteDeviceModal'));
        modal.show();
    }

    // Utility methods
    showLoadingState(elementId, message) {
        const element = document.getElementById(elementId);
        if (element) {
            element.innerHTML = `
                <tr>
                    <td colspan="10" class="text-center py-4">
                        <div class="spinner-border text-primary me-2" role="status">
                            <span class="visually-hidden">Loading...</span>
                        </div>
                        ${message}
                    </td>
                </tr>
            `;
        }
    }

    showEmptyState(elementId, content) {
        const element = document.getElementById(elementId);
        if (element) {
            element.innerHTML = `
                <tr>
                    <td colspan="10" class="text-center py-4">
                        ${content}
                    </td>
                </tr>
            `;
        }
    }

    setButtonLoading(button, loadingText) {
        button.disabled = !button.disabled;
        button.innerHTML = button.disabled ? loadingText : button.getAttribute('data-original-text') || loadingText;
        
        if (button.disabled) {
            button.setAttribute('data-original-text', button.innerHTML);
        }
    }

    showSuccessMessage(message) {
        this.showMessage(message, 'success');
    }

    showErrorMessage(message) {
        this.showMessage(message, 'danger');
    }

    showMessage(message, type) {
        // Remove existing alerts
        const existingAlerts = document.querySelectorAll('.alert');
        existingAlerts.forEach(alert => alert.remove());

        // Create new alert
        const alertDiv = document.createElement('div');
        alertDiv.className = `alert alert-${type} alert-dismissible fade show`;
        alertDiv.innerHTML = `
            <i class="fas fa-${type === 'success' ? 'check-circle' : 'exclamation-triangle'} me-2"></i>
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        `;

        // Insert after card header
        const cardBody = document.querySelector('.card-body');
        if (cardBody) {
            cardBody.insertBefore(alertDiv, cardBody.firstChild);
        }

        // Auto remove after 5 seconds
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

// Initialize when DOM is ready
document.addEventListener('DOMContentLoaded', function() {
    console.log('DOM loaded, initializing DevicesManager...');
    window.devicesManager = new DevicesManager();
});
