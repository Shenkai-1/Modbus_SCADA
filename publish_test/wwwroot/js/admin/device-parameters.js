// Admin Device Parameters Management - JavaScript API Integration
class DeviceParametersManager {
    constructor() {
        this.parameters = [];
        this.init();
    }

    async init() {
        console.log('DeviceParametersManager: Initializing...');
        await this.loadParameters();
        this.setupEventListeners();
    }

    setupEventListeners() {
        // Add Parameter Form
        const addForm = document.getElementById('addParameterForm');
        if (addForm) {
            addForm.addEventListener('submit', (e) => this.handleAddParameter(e));
        }

        // Edit Parameter Form
        const editForm = document.getElementById('editParameterForm');
        if (editForm) {
            editForm.addEventListener('submit', (e) => this.handleEditParameter(e));
        }

        // Delete Parameter Form
        const deleteForm = document.getElementById('deleteParameterForm');
        if (deleteForm) {
            deleteForm.addEventListener('submit', (e) => this.handleDeleteParameter(e));
        }
    }

    async loadParameters() {
        try {
            console.log('DeviceParametersManager: Loading parameters...');
            this.showLoadingState('parameters-table-body', 'Đang tải tham số...');

            const response = await fetch('/api/DeviceParameters');
            if (!response.ok) {
                throw new Error(`Failed to load parameters: ${response.status}`);
            }

            this.parameters = await response.json();
            console.log('DeviceParametersManager: Loaded parameters:', this.parameters);
            this.renderParametersTable();
        } catch (error) {
            console.error('DeviceParametersManager: Error loading parameters:', error);
            this.showErrorMessage('Lỗi khi tải danh sách tham số: ' + error.message);
            this.showEmptyState('parameters-table-body', 'Lỗi khi tải dữ liệu tham số');
        }
    }

    renderParametersTable() {
        const tbody = document.getElementById('parameters-table-body');
        if (!tbody) {
            console.error('DeviceParametersManager: parameters-table-body not found');
            return;
        }

        if (this.parameters.length === 0) {
            this.showEmptyState('parameters-table-body', 
                '<i class="fas fa-cogs fa-3x text-muted mb-3"></i>' +
                '<h5 class="text-muted">Chưa có tham số nào</h5>' +
                '<p class="text-muted">Bấm "Thêm tham số" để tạo tham số đầu tiên</p>'
            );
            return;
        }

        tbody.innerHTML = '';
        this.parameters.forEach(parameter => {
            const row = this.createParameterRow(parameter);
            tbody.appendChild(row);
        });
    }

    createParameterRow(parameter) {
        const tr = document.createElement('tr');
        
        const statusBadge = parameter.isActive 
            ? '<span class="badge bg-success">Hoạt động</span>'
            : '<span class="badge bg-secondary">Không hoạt động</span>';

        tr.innerHTML = `
            <td>${parameter.displayOrder}</td>
            <td>
                <strong>${this.escapeHtml(parameter.name)}</strong>
                <br><small class="text-muted">Code: ${this.escapeHtml(parameter.code)}</small>
            </td>
            <td><code>0x${parameter.registerAddress.toString(16).toUpperCase().padStart(4, '0')}</code></td>
            <td><span class="badge bg-info">${parameter.dataType}</span></td>
            <td>${parameter.unit || '-'}</td>
            <td>${parameter.minValue} ~ ${parameter.maxValue}</td>
            <td>${parameter.decimalPlaces}</td>
            <td><span class="badge bg-primary">${parameter.functionCode}</span></td>
            <td>${statusBadge}</td>
            <td>
                <div class="btn-group btn-group-sm" role="group">
                    <button class="btn btn-outline-success toggle-parameter-btn" 
                            data-parameter-id="${parameter.id}"
                            data-current-status="${parameter.isActive}"
                            title="${parameter.isActive ? 'Tắt tham số' : 'Bật tham số'}">
                        <i class="fas fa-${parameter.isActive ? 'toggle-on' : 'toggle-off'}"></i>
                    </button>
                    <button class="btn btn-outline-primary edit-parameter-btn" 
                            data-parameter-id="${parameter.id}"
                            title="Chỉnh sửa">
                        <i class="fas fa-edit"></i>
                    </button>
                    <button class="btn btn-outline-danger delete-parameter-btn" 
                            data-parameter-id="${parameter.id}"
                            title="Xóa">
                        <i class="fas fa-trash"></i>
                    </button>
                </div>
            </td>
        `;

        // Add event listeners
        const toggleBtn = tr.querySelector('.toggle-parameter-btn');
        const editBtn = tr.querySelector('.edit-parameter-btn');
        const deleteBtn = tr.querySelector('.delete-parameter-btn');

        if (toggleBtn) {
            toggleBtn.addEventListener('click', () => this.handleToggleParameter(parameter));
        }

        if (editBtn) {
            editBtn.addEventListener('click', () => this.showEditModal(parameter));
        }

        if (deleteBtn) {
            deleteBtn.addEventListener('click', () => this.showDeleteModal(parameter));
        }

        return tr;
    }

    async handleToggleParameter(parameter) {
        try {
            const newStatus = !parameter.isActive;
            console.log(`DeviceParametersManager: Toggling parameter ${parameter.id} to ${newStatus}`);

            const response = await fetch(`/api/DeviceParameters/${parameter.id}/toggle-active`, {
                method: 'PATCH',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify(newStatus)
            });

            if (!response.ok) {
                const errorData = await response.text();
                throw new Error(`Lỗi ${response.status}: ${errorData}`);
            }

            console.log('DeviceParametersManager: Parameter toggled successfully');
            await this.loadParameters();
            this.showSuccessMessage(`${newStatus ? 'Bật' : 'Tắt'} tham số thành công!`);

        } catch (error) {
            console.error('DeviceParametersManager: Error toggling parameter:', error);
            this.showErrorMessage('Lỗi khi thay đổi trạng thái tham số: ' + error.message);
        }
    }

    async handleAddParameter(event) {
        event.preventDefault();
        
        const submitBtn = event.target.querySelector('button[type="submit"]');
        const originalText = submitBtn.innerHTML;
        
        try {
            this.setButtonLoading(submitBtn, '<i class="fas fa-spinner fa-spin me-1"></i>Đang lưu...');

            const formData = new FormData(event.target);
            const parameterData = {
                name: formData.get('name'),
                code: formData.get('code'),
                registerAddress: parseInt(formData.get('registerAddress')),
                dataType: formData.get('dataType'),
                unit: formData.get('unit') || null,
                minValue: parseFloat(formData.get('minValue')),
                maxValue: parseFloat(formData.get('maxValue')),
                decimalPlaces: parseInt(formData.get('decimalPlaces')),
                functionCode: formData.get('functionCode'),
                displayOrder: parseInt(formData.get('displayOrder')),
                description: formData.get('description') || null,
                isActive: formData.has('isActive'),
                enableAlarm: formData.has('enableAlarm'),
                lowAlarm: parseFloat(formData.get('lowAlarm')),
                highAlarm: parseFloat(formData.get('highAlarm')),
                alarmMessage: formData.get('alarmMessage') || null
            };

            console.log('DeviceParametersManager: Adding parameter:', parameterData);

            const response = await fetch('/api/DeviceParameters', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify(parameterData)
            });

            if (!response.ok) {
                const errorData = await response.text();
                throw new Error(`Lỗi ${response.status}: ${errorData}`);
            }

            const newParameter = await response.json();
            console.log('DeviceParametersManager: Parameter added successfully:', newParameter);

            // Close modal and refresh data
            const modal = bootstrap.Modal.getInstance(document.getElementById('addParameterModal'));
            modal.hide();
            
            event.target.reset();
            await this.loadParameters();
            this.showSuccessMessage('Thêm tham số thành công!');

        } catch (error) {
            console.error('DeviceParametersManager: Error adding parameter:', error);
            this.showErrorMessage('Lỗi khi thêm tham số: ' + error.message);
        } finally {
            this.setButtonLoading(submitBtn, originalText);
        }
    }

    async handleEditParameter(event) {
        event.preventDefault();
        
        const submitBtn = event.target.querySelector('button[type="submit"]');
        const originalText = submitBtn.innerHTML;
        
        try {
            this.setButtonLoading(submitBtn, '<i class="fas fa-spinner fa-spin me-1"></i>Đang cập nhật...');

            const formData = new FormData(event.target);
            const parameterId = parseInt(formData.get('id'));
            const parameterData = {
                name: formData.get('name'),
                code: formData.get('code'),
                registerAddress: parseInt(formData.get('registerAddress')),
                dataType: formData.get('dataType'),
                unit: formData.get('unit') || null,
                minValue: parseFloat(formData.get('minValue')),
                maxValue: parseFloat(formData.get('maxValue')),
                decimalPlaces: parseInt(formData.get('decimalPlaces')),
                functionCode: formData.get('functionCode'),
                displayOrder: parseInt(formData.get('displayOrder')),
                description: formData.get('description') || null,
                isActive: formData.has('isActive'),
                enableAlarm: formData.has('enableAlarm'),
                lowAlarm: parseFloat(formData.get('lowAlarm')),
                highAlarm: parseFloat(formData.get('highAlarm')),
                alarmMessage: formData.get('alarmMessage') || null
            };

            console.log('DeviceParametersManager: Updating parameter:', parameterId, parameterData);

            const response = await fetch(`/api/DeviceParameters/${parameterId}`, {
                method: 'PUT',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify(parameterData)
            });

            if (!response.ok) {
                const errorData = await response.text();
                throw new Error(`Lỗi ${response.status}: ${errorData}`);
            }

            console.log('DeviceParametersManager: Parameter updated successfully');

            // Close modal and refresh data
            const modal = bootstrap.Modal.getInstance(document.getElementById('editParameterModal'));
            modal.hide();
            
            await this.loadParameters();
            this.showSuccessMessage('Cập nhật tham số thành công!');

        } catch (error) {
            console.error('DeviceParametersManager: Error updating parameter:', error);
            this.showErrorMessage('Lỗi khi cập nhật tham số: ' + error.message);
        } finally {
            this.setButtonLoading(submitBtn, originalText);
        }
    }

    async handleDeleteParameter(event) {
        event.preventDefault();
        
        const submitBtn = event.target.querySelector('button[type="submit"]');
        const originalText = submitBtn.innerHTML;
        
        try {
            this.setButtonLoading(submitBtn, '<i class="fas fa-spinner fa-spin me-1"></i>Đang xóa...');

            const formData = new FormData(event.target);
            const parameterId = parseInt(formData.get('id'));

            console.log('DeviceParametersManager: Deleting parameter:', parameterId);

            const response = await fetch(`/api/DeviceParameters/${parameterId}`, {
                method: 'DELETE'
            });

            if (!response.ok) {
                const errorData = await response.text();
                throw new Error(`Lỗi ${response.status}: ${errorData}`);
            }

            console.log('DeviceParametersManager: Parameter deleted successfully');

            // Close modal and refresh data
            const modal = bootstrap.Modal.getInstance(document.getElementById('deleteParameterModal'));
            modal.hide();
            
            await this.loadParameters();
            this.showSuccessMessage('Xóa tham số thành công!');

        } catch (error) {
            console.error('DeviceParametersManager: Error deleting parameter:', error);
            this.showErrorMessage('Lỗi khi xóa tham số: ' + error.message);
        } finally {
            this.setButtonLoading(submitBtn, originalText);
        }
    }

    showEditModal(parameter) {
        // Populate edit form
        document.getElementById('editParameterId').value = parameter.id;
        document.getElementById('editParameterName').value = parameter.name;
        document.getElementById('editParameterCode').value = parameter.code;
        document.getElementById('editParameterRegisterAddress').value = parameter.registerAddress;
        document.getElementById('editParameterDataType').value = parameter.dataType;
        document.getElementById('editParameterUnit').value = parameter.unit || '';
        document.getElementById('editParameterMinValue').value = parameter.minValue;
        document.getElementById('editParameterMaxValue').value = parameter.maxValue;
        document.getElementById('editParameterDecimalPlaces').value = parameter.decimalPlaces;
        document.getElementById('editParameterFunctionCode').value = parameter.functionCode;
        document.getElementById('editParameterDisplayOrder').value = parameter.displayOrder;
        document.getElementById('editParameterDescription').value = parameter.description || '';
        document.getElementById('editParameterIsActive').checked = parameter.isActive;
        
        // Populate alarm fields
        const enableAlarmCheckbox = document.getElementById('editEnableAlarm');
        const alarmConfig = document.getElementById('editAlarmConfig');
        
        if (parameter.enableAlarm) {
            enableAlarmCheckbox.checked = true;
            alarmConfig.style.display = 'block';
            document.getElementById('editLowAlarm').value = parameter.lowAlarm || 0;
            document.getElementById('editHighAlarm').value = parameter.highAlarm || 100;
            document.getElementById('editAlarmMessage').value = parameter.alarmMessage || '';
        } else {
            enableAlarmCheckbox.checked = false;
            alarmConfig.style.display = 'none';
        }

        // Show modal
        const modal = new bootstrap.Modal(document.getElementById('editParameterModal'));
        modal.show();
    }

    showDeleteModal(parameter) {
        // Populate delete form
        document.getElementById('deleteParameterId').value = parameter.id;
        document.getElementById('deleteParameterName').textContent = parameter.name;

        // Show modal
        const modal = new bootstrap.Modal(document.getElementById('deleteParameterModal'));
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
    console.log('DOM loaded, initializing DeviceParametersManager...');
    window.deviceParametersManager = new DeviceParametersManager();
});
