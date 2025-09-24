// Admin Areas Management - JavaScript API Integration
class AreasManager {
    constructor() {
        this.areas = [];
        this.init();
    }

    async init() {
        console.log('AreasManager: Initializing...');
        await this.loadAreas();
        this.setupEventListeners();
    }

    setupEventListeners() {
        // Add Area Form
        const addForm = document.getElementById('addAreaForm');
        if (addForm) {
            addForm.addEventListener('submit', (e) => this.handleAddArea(e));
        }

        // Edit Area Form
        const editForm = document.getElementById('editAreaForm');
        if (editForm) {
            editForm.addEventListener('submit', (e) => this.handleEditArea(e));
        }

        // Delete Area Form
        const deleteForm = document.getElementById('deleteAreaForm');
        if (deleteForm) {
            deleteForm.addEventListener('submit', (e) => this.handleDeleteArea(e));
        }
    }

    async loadAreas() {
        try {
            console.log('AreasManager: Loading areas...');
            this.showLoadingState('areas-table-body', 'Đang tải khu vực...');

            const response = await fetch('/api/area');
            if (!response.ok) {
                throw new Error(`Failed to load areas: ${response.status}`);
            }

            this.areas = await response.json();
            console.log('AreasManager: Loaded areas:', this.areas);
            this.renderAreasTable();
        } catch (error) {
            console.error('AreasManager: Error loading areas:', error);
            this.showErrorMessage('Lỗi khi tải danh sách khu vực: ' + error.message);
            this.showEmptyState('areas-table-body', 'Lỗi khi tải dữ liệu khu vực');
        }
    }

    renderAreasTable() {
        const tbody = document.getElementById('areas-table-body');
        if (!tbody) {
            console.error('AreasManager: areas-table-body not found');
            return;
        }

        if (this.areas.length === 0) {
            this.showEmptyState('areas-table-body', 
                '<i class="fas fa-map-marker-alt fa-3x text-muted mb-3"></i>' +
                '<h5 class="text-muted">Chưa có khu vực nào</h5>' +
                '<p class="text-muted">Bấm "Thêm khu vực" để tạo khu vực đầu tiên</p>'
            );
            return;
        }

        tbody.innerHTML = '';
        this.areas.forEach(area => {
            const row = this.createAreaRow(area);
            tbody.appendChild(row);
        });
    }

    createAreaRow(area) {
        const tr = document.createElement('tr');
        
        const statusBadge = area.isActive 
            ? '<span class="badge bg-success">Hoạt động</span>'
            : '<span class="badge bg-secondary">Không hoạt động</span>';
        
        const createdAt = new Date(area.createdAt).toLocaleDateString('vi-VN', {
            day: '2-digit',
            month: '2-digit',
            year: 'numeric',
            hour: '2-digit',
            minute: '2-digit'
        });

        tr.innerHTML = `
            <td>${area.id}</td>
            <td>
                <strong>${this.escapeHtml(area.name)}</strong>
                ${area.description ? `<br><small class="text-muted">${this.escapeHtml(area.description)}</small>` : ''}
            </td>
            <td><span class="badge bg-info">${area.deviceCount}</span></td>
            <td>${statusBadge}</td>
            <td>${createdAt}</td>
            <td>
                <div class="btn-group btn-group-sm" role="group">
                    <button class="btn btn-outline-primary edit-area-btn" 
                            data-area-id="${area.id}"
                            title="Chỉnh sửa">
                        <i class="fas fa-edit"></i>
                    </button>
                    <button class="btn btn-outline-danger delete-area-btn" 
                            data-area-id="${area.id}"
                            title="Xóa">
                        <i class="fas fa-trash"></i>
                    </button>
                </div>
            </td>
        `;

        // Add event listeners for edit and delete buttons
        const editBtn = tr.querySelector('.edit-area-btn');
        const deleteBtn = tr.querySelector('.delete-area-btn');

        if (editBtn) {
            editBtn.addEventListener('click', () => this.showEditModal(area));
        }

        if (deleteBtn) {
            deleteBtn.addEventListener('click', () => this.showDeleteModal(area));
        }

        return tr;
    }

    async handleAddArea(event) {
        event.preventDefault();
        
        const submitBtn = event.target.querySelector('button[type="submit"]');
        const originalText = submitBtn.innerHTML;
        
        try {
            this.setButtonLoading(submitBtn, '<i class="fas fa-spinner fa-spin me-1"></i>Đang lưu...');

            const formData = new FormData(event.target);
            const areaData = {
                name: formData.get('name'),
                description: formData.get('description') || null
            };

            console.log('AreasManager: Adding area:', areaData);

            const response = await fetch('/api/area', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify(areaData)
            });

            if (!response.ok) {
                const errorData = await response.text();
                throw new Error(`Lỗi ${response.status}: ${errorData}`);
            }

            const newArea = await response.json();
            console.log('AreasManager: Area added successfully:', newArea);

            // Close modal and refresh data
            const modal = bootstrap.Modal.getInstance(document.getElementById('addAreaModal'));
            modal.hide();
            
            event.target.reset();
            await this.loadAreas();
            this.showSuccessMessage('Thêm khu vực thành công!');

        } catch (error) {
            console.error('AreasManager: Error adding area:', error);
            this.showErrorMessage('Lỗi khi thêm khu vực: ' + error.message);
        } finally {
            this.setButtonLoading(submitBtn, originalText);
        }
    }

    async handleEditArea(event) {
        event.preventDefault();
        
        const submitBtn = event.target.querySelector('button[type="submit"]');
        const originalText = submitBtn.innerHTML;
        
        try {
            this.setButtonLoading(submitBtn, '<i class="fas fa-spinner fa-spin me-1"></i>Đang cập nhật...');

            const formData = new FormData(event.target);
            const areaId = parseInt(formData.get('id'));
            const areaData = {
                name: formData.get('name'),
                description: formData.get('description') || null,
                isActive: formData.has('isActive')
            };

            console.log('AreasManager: Updating area:', areaId, areaData);

            const response = await fetch(`/api/area/${areaId}`, {
                method: 'PUT',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify(areaData)
            });

            if (!response.ok) {
                const errorData = await response.text();
                throw new Error(`Lỗi ${response.status}: ${errorData}`);
            }

            console.log('AreasManager: Area updated successfully');

            // Close modal and refresh data
            const modal = bootstrap.Modal.getInstance(document.getElementById('editAreaModal'));
            modal.hide();
            
            await this.loadAreas();
            this.showSuccessMessage('Cập nhật khu vực thành công!');

        } catch (error) {
            console.error('AreasManager: Error updating area:', error);
            this.showErrorMessage('Lỗi khi cập nhật khu vực: ' + error.message);
        } finally {
            this.setButtonLoading(submitBtn, originalText);
        }
    }

    async handleDeleteArea(event) {
        event.preventDefault();
        
        const submitBtn = event.target.querySelector('button[type="submit"]');
        const originalText = submitBtn.innerHTML;
        
        try {
            this.setButtonLoading(submitBtn, '<i class="fas fa-spinner fa-spin me-1"></i>Đang xóa...');

            const formData = new FormData(event.target);
            const areaId = parseInt(formData.get('id'));

            console.log('AreasManager: Deleting area:', areaId);

            const response = await fetch(`/api/area/${areaId}`, {
                method: 'DELETE'
            });

            if (!response.ok) {
                const errorData = await response.text();
                throw new Error(`Lỗi ${response.status}: ${errorData}`);
            }

            console.log('AreasManager: Area deleted successfully');

            // Close modal and refresh data
            const modal = bootstrap.Modal.getInstance(document.getElementById('deleteAreaModal'));
            modal.hide();
            
            await this.loadAreas();
            this.showSuccessMessage('Xóa khu vực thành công!');

        } catch (error) {
            console.error('AreasManager: Error deleting area:', error);
            this.showErrorMessage('Lỗi khi xóa khu vực: ' + error.message);
        } finally {
            this.setButtonLoading(submitBtn, originalText);
        }
    }

    showEditModal(area) {
        // Populate edit form
        document.getElementById('editAreaId').value = area.id;
        document.getElementById('editAreaName').value = area.name;
        document.getElementById('editAreaDescription').value = area.description || '';
        document.getElementById('editIsActive').checked = area.isActive;

        // Show modal
        const modal = new bootstrap.Modal(document.getElementById('editAreaModal'));
        modal.show();
    }

    showDeleteModal(area) {
        // Populate delete form
        document.getElementById('deleteAreaId').value = area.id;
        document.getElementById('deleteAreaName').textContent = area.name;

        // Show modal
        const modal = new bootstrap.Modal(document.getElementById('deleteAreaModal'));
        modal.show();
    }

    // Utility methods
    showLoadingState(elementId, message) {
        const element = document.getElementById(elementId);
        if (element) {
            element.innerHTML = `
                <tr>
                    <td colspan="6" class="text-center py-4">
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
                    <td colspan="6" class="text-center py-4">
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
    console.log('DOM loaded, initializing AreasManager...');
    window.areasManager = new AreasManager();
});
