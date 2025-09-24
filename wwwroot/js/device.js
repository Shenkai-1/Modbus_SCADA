// Device page JavaScript for TNS_M5320
class PM5320DeviceManager {
    constructor() {
        this.refreshInterval = null;
        this.isAutoRefresh = true;
        this.currentDeviceId = null;
        this.devices = [];
        this.currentReadings = [];
        this.currentDeviceData = null; // Store comprehensive device data
        this.charts = {};
        this.isAdmin = false; // Will be set based on server-side info
        
        // API Base URL for external API calls
        this.apiBaseUrl = window.location.origin;
        
        this.initializeDevice();
    }

    async initializeDevice() {
        console.log('Initializing device...');
        
        // Wait a bit for DOM to be fully ready
        await new Promise(resolve => setTimeout(resolve, 100));
        
        // Check admin status from DOM
        this.checkAdminStatus();
        
        // Get deviceId from URL parameter (prioritize this over server-side)
        const urlParams = new URLSearchParams(window.location.search);
        let preSelectedDeviceId = null;
        const urlDeviceId = urlParams.get('deviceId');
        if (urlDeviceId) {
            preSelectedDeviceId = parseInt(urlDeviceId);
            console.log('Pre-selected device ID from URL parameter:', preSelectedDeviceId);
        } else {
            // Fallback to server-side data
            const selectedDeviceElement = document.querySelector('[data-selected-device-id]');
            if (selectedDeviceElement) {
                preSelectedDeviceId = parseInt(selectedDeviceElement.dataset.selectedDeviceId);
                console.log('Pre-selected device ID from server-side:', preSelectedDeviceId);
            } else {
                console.log('No pre-selected device found in URL or server-side');
            }
        }
        
        await this.loadDevices();
        this.setupEventListeners();
        this.setupTabs();
        this.initializeDateFilters();
        this.initializeCharts();
        
        // Select device: prioritize URL parameter, then first device if available
        if (preSelectedDeviceId && this.devices.some(d => d.id === preSelectedDeviceId)) {
            console.log('Selecting device from parameter:', preSelectedDeviceId);
            await this.selectDevice(preSelectedDeviceId);
        } else if (this.devices.length > 0 && !this.currentDeviceId) {
            console.log('Auto-selecting first device:', this.devices[0]);
            await this.selectDevice(this.devices[0].id);
        } else if (preSelectedDeviceId) {
            console.warn('Device ID', preSelectedDeviceId, 'not found in available devices:', this.devices.map(d => d.id));
        }
        
        this.startAutoRefresh();
        console.log('Device initialization complete');
    }

    checkAdminStatus() {
        // Check if config tab exists (it's only rendered for Admin users)
        const configTab = document.getElementById('config-tab');
        this.isAdmin = configTab !== null;
        console.log('User admin status:', this.isAdmin);
    }

    async loadDevices() {
        try {
            console.log('Loading devices from API...');
            const response = await fetch('/api/devices');
            console.log('API response status:', response.status);
            
            if (response.ok) {
                this.devices = await response.json();
                console.log('Devices loaded from API:', this.devices);
                
                // Nếu không có device nào từ API, tạo dữ liệu mẫu
                if (!this.devices || this.devices.length === 0) {
                    console.log('No devices from API, creating sample devices');
                    this.devices = this.createSampleDevices();
                }
                
                this.populateDeviceSelector();
                this.populateSidebar();
            } else {
                console.error('Error loading devices:', response.statusText);
                // Fallback to sample data
                console.log('Falling back to sample devices');
                this.devices = this.createSampleDevices();
                this.populateDeviceSelector();
                this.populateSidebar();
            }
        } catch (error) {
            console.error('Error loading devices:', error);
            // Fallback to sample data
            console.log('Exception occurred, falling back to sample devices');
            this.devices = this.createSampleDevices();
            this.populateDeviceSelector();
            this.populateSidebar();
            this.showAlert('Không thể kết nối API, sử dụng dữ liệu mẫu', 'warning');
        }
    }

    createSampleDevices() {
        return [
            {
                id: 1,
                name: "PM5320 Device 01",
                ipAddress: "192.168.1.51",
                port: 502,
                slaveId: 255,
                timeout: 5000,
                isActive: true,
                description: "Thiết bị PM5320 mẫu số 1",
                createdAt: new Date(),
                lastUpdated: new Date()
            },
            {
                id: 2,
                name: "PM5320 Device 02",
                ipAddress: "192.168.1.52",
                port: 502,
                slaveId: 255,
                timeout: 5000,
                isActive: true,
                description: "Thiết bị PM5320 mẫu số 2",
                createdAt: new Date(),
                lastUpdated: new Date()
            },
            {
                id: 3,
                name: "PM5320 Device 03",
                ipAddress: "192.168.1.53",
                port: 502,
                slaveId: 255,
                timeout: 5000,
                isActive: false,
                description: "Thiết bị PM5320 mẫu số 3 (Offline)",
                createdAt: new Date(),
                lastUpdated: new Date()
            }
        ];
    }

    populateDeviceSelector() {
        const selector = document.getElementById('deviceSelector');
        if (!selector) {
            console.error('Device selector element not found! Make sure element with id="deviceSelector" exists in HTML');
            console.log('Available elements with selector-like IDs:', document.querySelectorAll('[id*="selector"]'));
            return;
        }

        console.log('Populating device selector with devices:', this.devices);
        
        
        // Add devices
        if (this.devices && this.devices.length > 0) {
            this.devices.forEach(device => {
                const option = document.createElement('option');
                option.value = device.id;
                option.textContent = `${device.name} (${device.ipAddress})`;
                selector.appendChild(option);
                console.log('Added device option:', device.name, device.ipAddress);
            });
        } else {
            selector.innerHTML = '<option value="">-- Không có thiết bị nào --</option>';
        }
        
        // Remove existing event listeners and add new one
        selector.removeEventListener('change', this.handleDeviceChange);
        this.handleDeviceChange = (e) => {
            const deviceId = e.target.value;
            if (deviceId) {
                console.log('Device selected:', deviceId);
                this.selectDevice(parseInt(deviceId));
            }
        };
        selector.addEventListener('change', this.handleDeviceChange);
        console.log('Device selector populated successfully with', this.devices.length, 'devices');
    }

    populateSidebar() {
        const sidebar = document.querySelector('.sidebar-menu');
        if (!sidebar) return;

        // Clear existing items except header
        const header = sidebar.querySelector('.menu-header');
        sidebar.innerHTML = '';
        if (header) sidebar.appendChild(header);

        this.devices.forEach(device => {
            const listItem = document.createElement('li');
            listItem.className = 'tree-item';
            listItem.setAttribute('data-device-id', device.id);
            listItem.innerHTML = `
                <i class="fas fa-microchip"></i>
                ${device.name}
            `;
            
            listItem.addEventListener('click', () => {
                this.selectDevice(device.id);
            });
            
            sidebar.appendChild(listItem);
        });
    }

    async selectDevice(deviceId) {
        try {
            console.log('Selecting device:', deviceId);
            this.currentDeviceId = deviceId;
            
            // Show loading state
            this.setRefreshButtonLoading(true);
            
            // Update UI
            this.updateSelectedDevice(deviceId);
            this.updateDeviceSelector(deviceId);
            
            // Check connection status first
            await this.updateDeviceConnectionStatus(deviceId);
            
            // Load device data
            await this.loadDeviceData(deviceId);
            
            // Show device content
            document.getElementById('deviceNotSelected').style.display = 'none';
            document.getElementById('deviceContent').style.display = 'block';
            
            // If config tab is currently active and user is admin, load config data
            const configTab = document.getElementById('config');
            if (configTab && configTab.classList.contains('active') && this.isAdmin) {
                console.log('Config tab is active, loading config data...');
                await this.loadConfigData();
            }
            
            console.log('Device selected successfully:', deviceId);
            
        } catch (error) {
            console.error('Error selecting device:', error);
            this.showAlert('Lỗi khi tải dữ liệu thiết bị', 'danger');
            this.showConnectionStatus('disconnected', 'Lỗi kết nối');
        } finally {
            this.setRefreshButtonLoading(false);
        }
    }

    updateSelectedDevice(deviceId) {
        // Update sidebar selection
        document.querySelectorAll('.tree-item').forEach(item => {
            item.classList.remove('selected');
        });
        
        const selectedItem = document.querySelector(`[data-device-id="${deviceId}"]`);
        if (selectedItem) {
            selectedItem.classList.add('selected');
        }
    }

    updateDeviceSelector(deviceId) {
        const selector = document.getElementById('deviceSelector');
        if (selector) {
            console.log('Updating device selector to deviceId:', deviceId);
            console.log('Available options:', Array.from(selector.options).map(opt => opt.value));
            selector.value = deviceId.toString();
            console.log('Selector value after update:', selector.value);
        } else {
            console.error('Device selector element not found!');
        }
    }

    async loadDeviceData(deviceId) {
        try {
            console.log(`Loading device data for device ID: ${deviceId}`);
            
            // Show loading state for measures
            this.showMeasuresLoading(true);
            
            // Step 1: Get device basic info from Devices API
            const deviceResponse = await fetch(`/api/devices/${deviceId}`);
            let deviceInfo = null;
            
            if (deviceResponse.ok) {
                deviceInfo = await deviceResponse.json();
                console.log('Device basic info:', deviceInfo);
                this.updateDeviceInfo(deviceInfo);
            } else {
                console.warn('Could not load device basic info from API');
                // Use fallback from local devices array
                deviceInfo = this.devices.find(d => d.id == deviceId);
                if (deviceInfo) {
                    this.updateDeviceInfo(deviceInfo);
                }
            }
            
            // Step 2: Get comprehensive device data from DeviceReadings API
            const deviceAllDataResponse = await fetch(`/api/DeviceReadings/device/${deviceId}/all`);
            
            if (deviceAllDataResponse.ok) {
                const deviceAllData = await deviceAllDataResponse.json();
                console.log('Device comprehensive data from DeviceReadings API:', deviceAllData);
                
                // Update measurements using the parameters data with latest readings
                if (deviceAllData.parameters && deviceAllData.parameters.length > 0) {
                    // Convert API response format to expected format for updateMeasurements
                    const readings = deviceAllData.parameters.map(param => {
                        const latestReading = param.latestReading;
                        return {
                            id: latestReading?.id || 0,
                            deviceId: deviceId,
                            deviceParameterId: param.parameterId,
                            parameterName: param.parameterName,
                            parameterCode: param.parameterCode,
                            value: latestReading?.value || 0,
                            unit: param.unit,
                            decimalPlaces: param.decimalPlaces,
                            isValid: latestReading?.isValid || false,
                            readingTime: latestReading?.readingTime || new Date(),
                            errorMessage: latestReading?.errorMessage || null
                        };
                    });
                    
                    this.currentReadings = readings;
                    this.currentDeviceData = deviceAllData; // Store for other tabs
                    this.updateMeasurements(readings);
                } else {
                    console.warn('No parameters found in device data');
                    this.updateMeasurements([]);
                }
                
                // Update connection status based on actual device connection
                this.updateConnectionStatus(deviceAllData.isConnected, deviceAllData.errorMessage);
                
            } else {
                console.warn('DeviceReadings API not available, using fallback method');
                await this.loadDeviceDataFallback(deviceId);
            }
            
            // Show device content and hide loading
            document.getElementById('deviceNotSelected').style.display = 'none';
            document.getElementById('deviceContent').style.display = 'block';
            this.showMeasuresLoading(false);
            
        } catch (error) {
            console.error('Error loading device data:', error);
            this.showMeasuresLoading(false);
            await this.loadDeviceDataFallback(deviceId);
        }
    }

    async loadDeviceDataFallback(deviceId) {
        try {
            // Fallback to individual API calls
            const deviceResponse = await fetch(`/api/devices/${deviceId}`);
            let device;
            
            if (deviceResponse.ok) {
                device = await deviceResponse.json();
            } else {
                console.warn('Device API not available, using sample data');
                device = this.devices.find(d => d.id == deviceId);
            }
            
            this.updateDeviceInfo(device);
            
            // Load current readings from API
            try {
                const currentResponse = await fetch(`/api/devicereadings/current/${deviceId}`);
                if (currentResponse.ok) {
                    const currentData = await currentResponse.json();
                    console.log('Current readings API Response:', currentData);
                    
                    if (currentData && currentData.parameters && currentData.parameters.length > 0) {
                        this.updateMeasurements(currentData.parameters);
                    } else {
                        const sampleReadings = this.createSampleReadings(deviceId);
                        this.updateMeasurements(sampleReadings);
                    }
                } else {
                    console.warn('Current readings API not available, using sample data');
                    const sampleReadings = this.createSampleReadings(deviceId);
                    this.updateMeasurements(sampleReadings);
                }
            } catch (readingError) {
                console.warn('Error accessing readings API:', readingError);
                const sampleReadings = this.createSampleReadings(deviceId);
                this.updateMeasurements(sampleReadings);
            }
            
            // Update connection status
            this.updateConnectionStatus(device && device.isActive);
            this.showMeasuresLoading(false);
            
        } catch (error) {
            console.error('Error in fallback method:', error);
            // Complete fallback with sample data
            const device = this.devices.find(d => d.id == deviceId);
            this.updateDeviceInfo(device);
            const sampleReadings = this.createSampleReadings(deviceId);
            this.updateMeasurements(sampleReadings);
            this.updateConnectionStatus(false);
            this.showMeasuresLoading(false);
        }
    }

    createSampleReadings(deviceId) {
        const baseTime = new Date();
        return [
            // Voltage measurements - L1, L2, L3
            {
                id: 1, deviceId: deviceId, deviceParameterId: 1,
                parameterName: "Điện áp L1-N", parameterCode: "VOLTAGE_L1N",
                value: 230.5 + (Math.random() - 0.5) * 5, unit: "V", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 2, deviceId: deviceId, deviceParameterId: 2,
                parameterName: "Điện áp L2-N", parameterCode: "VOLTAGE_L2N",
                value: 231.2 + (Math.random() - 0.5) * 5, unit: "V", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 3, deviceId: deviceId, deviceParameterId: 3,
                parameterName: "Điện áp L3-N", parameterCode: "VOLTAGE_L3N",
                value: 229.8 + (Math.random() - 0.5) * 5, unit: "V", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 4, deviceId: deviceId, deviceParameterId: 4,
                parameterName: "Điện áp L1-L2", parameterCode: "VOLTAGE_L1L2",
                value: 400.1 + (Math.random() - 0.5) * 8, unit: "V", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 5, deviceId: deviceId, deviceParameterId: 5,
                parameterName: "Điện áp L2-L3", parameterCode: "VOLTAGE_L2L3",
                value: 399.8 + (Math.random() - 0.5) * 8, unit: "V", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 6, deviceId: deviceId, deviceParameterId: 6,
                parameterName: "Điện áp L3-L1", parameterCode: "VOLTAGE_L3L1",
                value: 400.3 + (Math.random() - 0.5) * 8, unit: "V", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            // Current measurements - A, B, C
            {
                id: 7, deviceId: deviceId, deviceParameterId: 7,
                parameterName: "Dòng điện pha A", parameterCode: "CURRENT_A",
                value: 12.5 + (Math.random() - 0.5) * 2, unit: "A", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 8, deviceId: deviceId, deviceParameterId: 8,
                parameterName: "Dòng điện pha B", parameterCode: "CURRENT_B",
                value: 11.8 + (Math.random() - 0.5) * 2, unit: "A", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 9, deviceId: deviceId, deviceParameterId: 9,
                parameterName: "Dòng điện pha C", parameterCode: "CURRENT_C",
                value: 12.1 + (Math.random() - 0.5) * 2, unit: "A", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 10, deviceId: deviceId, deviceParameterId: 10,
                parameterName: "Dòng điện trung tính", parameterCode: "CURRENT_N",
                value: 0.5 + (Math.random() - 0.5) * 0.5, unit: "A", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            // Power measurements
            {
                id: 11, deviceId: deviceId, deviceParameterId: 11,
                parameterName: "Công suất tác dụng pha A", parameterCode: "ACTIVE_POWER_A",
                value: 2.8 + (Math.random() - 0.5) * 0.5, unit: "kW", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 12, deviceId: deviceId, deviceParameterId: 12,
                parameterName: "Công suất tác dụng pha B", parameterCode: "ACTIVE_POWER_B",
                value: 2.7 + (Math.random() - 0.5) * 0.5, unit: "kW", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 13, deviceId: deviceId, deviceParameterId: 13,
                parameterName: "Công suất tác dụng pha C", parameterCode: "ACTIVE_POWER_C",
                value: 2.9 + (Math.random() - 0.5) * 0.5, unit: "kW", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 14, deviceId: deviceId, deviceParameterId: 14,
                parameterName: "Tổng công suất tác dụng", parameterCode: "TOTAL_ACTIVE_POWER",
                value: 8.4 + (Math.random() - 0.5) * 1, unit: "kW", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 15, deviceId: deviceId, deviceParameterId: 15,
                parameterName: "Công suất phản kháng tổng", parameterCode: "TOTAL_REACTIVE_POWER",
                value: 2.1 + (Math.random() - 0.5) * 0.5, unit: "kVAr", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 16, deviceId: deviceId, deviceParameterId: 16,
                parameterName: "Công suất biểu kiến tổng", parameterCode: "TOTAL_APPARENT_POWER",
                value: 8.7 + (Math.random() - 0.5) * 1, unit: "kVA", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            // Power factor measurements
            {
                id: 17, deviceId: deviceId, deviceParameterId: 17,
                parameterName: "Hệ số công suất pha A", parameterCode: "POWER_FACTOR_A",
                value: 0.85 + (Math.random() - 0.5) * 0.1, unit: "", decimalPlaces: 3,
                isValid: true, readingTime: baseTime
            },
            {
                id: 18, deviceId: deviceId, deviceParameterId: 18,
                parameterName: "Hệ số công suất pha B", parameterCode: "POWER_FACTOR_B",
                value: 0.87 + (Math.random() - 0.5) * 0.1, unit: "", decimalPlaces: 3,
                isValid: true, readingTime: baseTime
            },
            {
                id: 19, deviceId: deviceId, deviceParameterId: 19,
                parameterName: "Hệ số công suất pha C", parameterCode: "POWER_FACTOR_C",
                value: 0.86 + (Math.random() - 0.5) * 0.1, unit: "", decimalPlaces: 3,
                isValid: true, readingTime: baseTime
            },
            {
                id: 20, deviceId: deviceId, deviceParameterId: 20,
                parameterName: "Hệ số công suất tổng", parameterCode: "TOTAL_POWER_FACTOR",
                value: 0.86 + (Math.random() - 0.5) * 0.1, unit: "", decimalPlaces: 3,
                isValid: true, readingTime: baseTime
            },
            // Frequency
            {
                id: 21, deviceId: deviceId, deviceParameterId: 21,
                parameterName: "Tần số", parameterCode: "FREQUENCY",
                value: 50.0 + (Math.random() - 0.5) * 0.1, unit: "Hz", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            // Additional measurements
            {
                id: 22, deviceId: deviceId, deviceParameterId: 22,
                parameterName: "Nhiệt độ", parameterCode: "TEMPERATURE",
                value: 35.0 + (Math.random() - 0.5) * 5, unit: "°C", decimalPlaces: 1,
                isValid: true, readingTime: baseTime
            },
            {
                id: 23, deviceId: deviceId, deviceParameterId: 23,
                parameterName: "THD điện áp L1", parameterCode: "THD_VOLTAGE_L1",
                value: 2.5 + (Math.random() - 0.5) * 1, unit: "%", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            },
            {
                id: 24, deviceId: deviceId, deviceParameterId: 24,
                parameterName: "THD dòng điện A", parameterCode: "THD_CURRENT_A",
                value: 3.2 + (Math.random() - 0.5) * 1, unit: "%", decimalPlaces: 2,
                isValid: true, readingTime: baseTime
            }
        ];
    }

    updateDeviceInfo(device) {
        if (!device) return;
        
        console.log('Updating device info:', device);
        
        // Update device serial info
        const serialElement = document.getElementById('deviceSerial');
        if (serialElement) {
            if (device.protocol && device.ipAddress && device.port) {
                // From DeviceAllData API response
                serialElement.textContent = `${device.protocol} - ${device.ipAddress}:${device.port} (Slave: ${device.slaveId})`;
            } else if (device.ipAddress) {
                // From Device API response
                serialElement.textContent = `ModbusTCP - ${device.ipAddress}:${device.port || 502}`;
            } else {
                serialElement.textContent = `PM5000 - ${device.deviceName || device.name || 'METSEPM5320'}`;
            }
        }
        
        // Update connection status if available
        if (device.hasOwnProperty('isConnected')) {
            this.updateConnectionStatus(device.isConnected, device.errorMessage);
        }
        
        // Update device title if available
        const titleElement = document.querySelector('.device-code-title');
        if (titleElement && device.deviceName) {
            titleElement.textContent = device.deviceName;
        } else if (titleElement && device.name) {
            titleElement.textContent = device.name;
        }
        
        // Log additional device information
        if (device.totalParameters) {
            console.log(`Device has ${device.totalParameters} total parameters, ${device.activeParameters} active`);
            console.log(`Total readings: ${device.totalReadings}, Last updated: ${device.lastUpdated}`);
        }
    }

    updateMeasurements(readings) {
        const grid = document.getElementById('measurementsGrid');
        if (!grid) return;

        let parameters;
        if (Array.isArray(readings)) {
            // Direct array of readings
            parameters = readings;
        } else if (readings && readings.parameters) {
            // API response with parameters property
            parameters = readings.parameters;
        } else {
            console.warn('Invalid readings format');
            return;
        }

        if (!parameters || parameters.length === 0) {
            grid.innerHTML = '<div class="alert alert-info">Không có dữ liệu đọc được</div>';
            return;
        }

        // Create organized data structure like PM5320Web
        const organizedData = this.organizeParametersForDisplay(parameters);
        
        // Generate HTML for organized blocks
        let html = '';
        
        // Voltage measurements
        if (organizedData.voltage.length > 0) {
            html += this.generateMeasurementBlock('⚡ Điện áp', 'V', organizedData.voltage);
        }
        
        // Current measurements  
        if (organizedData.current.length > 0) {
            html += this.generateMeasurementBlock('🔌 Dòng điện', 'A', organizedData.current);
        }
        
        // Power measurements
        if (organizedData.power.length > 0) {
            html += this.generateMeasurementBlock('⚡ Công suất', 'kW', organizedData.power);
        }
        
        // Power factor measurements
        if (organizedData.powerFactor.length > 0) {
            html += this.generateMeasurementBlock('📊 Hệ số công suất', '', organizedData.powerFactor);
        }
        
        // Frequency measurements
        if (organizedData.frequency.length > 0) {
            html += this.generateMeasurementBlock('🌐 Tần số', 'Hz', organizedData.frequency);
        }
        
        // Additional measurements
        if (organizedData.additional.length > 0) {
            html += this.generateMeasurementBlock('📋 Khác', 'More', organizedData.additional);
        }
        
        grid.innerHTML = html;
    }

    organizeParametersForDisplay(parameters) {
        const organized = {
            voltage: [],
            current: [],
            power: [],
            powerFactor: [],
            frequency: [],
            additional: []
        };

        parameters.forEach(param => {
            const code = (param.parameterCode || param.code || '').toUpperCase();
            const name = param.parameterName || param.name || '';
            
            if (code.includes('VOLTAGE') || name.includes('Điện áp')) {
                organized.voltage.push(param);
            } else if (code.includes('CURRENT') || name.includes('Dòng điện')) {
                organized.current.push(param);
            } else if (code.includes('POWER') && !code.includes('FACTOR')) {
                organized.power.push(param);
            } else if (code.includes('POWER_FACTOR') || code.includes('FACTOR') || name.includes('Hệ số công suất')) {
                organized.powerFactor.push(param);
            } else if (code.includes('FREQUENCY') || name.includes('Tần số')) {
                organized.frequency.push(param);
            } else {
                organized.additional.push(param);
            }
        });

        return organized;
    }

    generateMeasurementBlock(title, unitHeader, parameters) {
        if (!parameters || parameters.length === 0) return '';

        // Hiển thị tối đa 4 dòng, các dòng còn lại ẩn, có nút More
        const maxRows = 4;
        const showRows = parameters.slice(0, maxRows);
        const blockId = 'block_' + Math.random().toString(36).substr(2, 9);

        const rows = showRows.map(param => {
            const value = param.isValid !== false ? 
                (param.value || 0).toFixed(param.decimalPlaces || 2) : 
                '--';
            const unit = param.unit || '';
            const label = param.parameterName || param.name || 'Unknown';
            return `
                <div class=\"data-row\">
                    <span class=\"data-label\">${label}</span>
                    <span class=\"data-value\">${value}</span>
                    <span class=\"data-unit\">${unit}</span>
                </div>
            `;
        }).join('');

        let moreButton = '';
        if (parameters.length > maxRows) {
            // Encode parameters as JSON for modal
            const paramsJson = encodeURIComponent(JSON.stringify(parameters));
            moreButton = `<button class=\"btn btn-link btn-sm p-0 mt-2\" onclick=\"window.deviceManager && window.deviceManager.showBlockDetailsModal('${title.replace(/'/g, "\\'")}', decodeURIComponent('${paramsJson}'), '${unitHeader.replace(/'/g, "\\'")}')\">Xem tất cả (${parameters.length})</button>`;
        }

        return `
            <div class=\"data-block\" id=\"${blockId}\">
                <div class=\"block-header\" style=\"background-color: #F0F0F0; color: #333333;\">
                    <span class=\"block-title\">${title}</span>
                    <span class=\"block-unit-header\">${unitHeader}</span>
                </div>
                <div class=\"block-body\">
                    ${rows}
                    ${moreButton}
                </div>
            </div>
        `;
    }

    // Hiển thị modal với toàn bộ dữ liệu block
    showBlockDetailsModal(title, parametersJson, unitHeader) {
        let parameters;
        try {
            parameters = typeof parametersJson === 'string' ? JSON.parse(parametersJson) : parametersJson;
        } catch (e) {
            parameters = [];
        }
        // Tạo modal nếu chưa có
        let modal = document.getElementById('blockDetailsModal');
        if (!modal) {
            modal = document.createElement('div');
            modal.id = 'blockDetailsModal';
            modal.className = 'modal fade';
            modal.tabIndex = -1;
            modal.innerHTML = `
                <div class=\"modal-dialog modal-lg\">
                    <div class=\"modal-content\">
                        <div class=\"modal-header\">
                            <h5 class=\"modal-title\"></h5>
                            <button type=\"button\" class=\"btn-close\" data-bs-dismiss=\"modal\"></button>
                        </div>
                        <div class=\"modal-body\">
                            <div class=\"block-details-table\"></div>
                        </div>
                    </div>
                </div>
            `;
            document.body.appendChild(modal);
        }
        // Điền dữ liệu
        modal.querySelector('.modal-title').textContent = title;
        const tableDiv = modal.querySelector('.block-details-table');
        let html = `<table class=\"table table-bordered table-striped\"><thead><tr><th>Tên thông số</th><th>Giá trị</th><th>Đơn vị</th></tr></thead><tbody>`;
        parameters.forEach(param => {
            const value = param.isValid !== false ? (param.value || 0).toFixed(param.decimalPlaces || 2) : '--';
            const unit = param.unit || '';
            const label = param.parameterName || param.name || 'Unknown';
            html += `<tr><td>${label}</td><td>${value}</td><td>${unit}</td></tr>`;
        });
        html += `</tbody></table>`;
        tableDiv.innerHTML = html;
        // Hiển thị modal (Bootstrap 5)
        if (window.bootstrap && window.bootstrap.Modal) {
            if (!modal._bsModal) {
                modal._bsModal = new window.bootstrap.Modal(modal);
            }
            modal._bsModal.show();
        } else {
            modal.style.display = 'block';
        }
    }

    updateConnectionStatus(isConnected, errorMessage = null) {
        const statusBadge = document.getElementById('connectionStatusBadge');
        if (statusBadge) {
            if (isConnected) {
                statusBadge.className = 'badge bg-success fs-6';
                statusBadge.innerHTML = '<i class="fas fa-link me-1"></i>Đã kết nối';
                statusBadge.title = 'Thiết bị đang hoạt động bình thường';
            } else {
                statusBadge.className = 'badge bg-danger fs-6';
                statusBadge.innerHTML = '<i class="fas fa-unlink me-1"></i>Ngắt kết nối';
                statusBadge.title = errorMessage || 'Không thể kết nối tới thiết bị';
            }
        }
        
        // Log connection status
        console.log(`Connection status: ${isConnected ? 'Connected' : 'Disconnected'}${errorMessage ? `, Error: ${errorMessage}` : ''}`);
    }

    async updateDeviceConnectionStatus(deviceId) {
        if (!deviceId) {
            this.showConnectionStatus('unknown', 'Chưa chọn thiết bị');
            return;
        }

        // Show connecting state with spinning icon
        this.showConnectionStatus('connecting', 'Đang kiểm tra kết nối...');

        try {
            const response = await fetch(`/api/deviceconnection/status/${deviceId}`);
            
            if (response.ok) {
                const status = await response.json();
                console.log('Device connection status:', status);
                
                const statusText = status.isConnected ? 'Kết nối' : 'Mất kết nối';
                const statusType = status.isConnected ? 'connected' : 'disconnected';
                
                this.showConnectionStatus(statusType, statusText);
                
                // Update detailed connection info if available
                if (status.lastUpdated) {
                    const lastUpdated = new Date(status.lastUpdated).toLocaleString('vi-VN');
                    console.log(`Device ${status.deviceName || deviceId} - Last updated: ${lastUpdated}`);
                    
                    // Update config tab connection details if exists
                    this.updateConnectionDetails(status);
                }
                
                return status.isConnected;
            } else {
                console.warn('Device connection API not available');
                this.showConnectionStatus('unknown', 'Không xác định');
                return false;
            }
        } catch (error) {
            console.error('Error checking device connection status:', error);
            this.showConnectionStatus('disconnected', 'Lỗi kết nối');
            return false;
        }
    }

    updateConnectionDetails(status) {
        // Update config tab connection details
        const responseTime = document.getElementById('responseTime');
        const lastConnection = document.getElementById('lastConnection');
        
        if (responseTime && status.responseTime) {
            responseTime.textContent = `${status.responseTime}ms`;
        }
        
        if (lastConnection && status.lastUpdated) {
            const lastUpdated = new Date(status.lastUpdated).toLocaleString('vi-VN');
            lastConnection.textContent = lastUpdated;
        }
    }

    showConnectionStatus(type, text) {
        const badge = document.getElementById('connectionStatusBadge');
        if (!badge) return;

        // Remove all status classes
        badge.className = 'badge fs-6';
        
        // Add appropriate status class
        switch (type) {
            case 'connecting':
                badge.classList.add('connecting');
                badge.innerHTML = '<i class="fas fa-spinner fa-spin me-1"></i>' + text;
                break;
            case 'connected':
                badge.classList.add('connected');
                badge.innerHTML = '<i class="fas fa-check-circle me-1"></i>' + text;
                break;
            case 'disconnected':
                badge.classList.add('disconnected');
                badge.innerHTML = '<i class="fas fa-times-circle me-1"></i>' + text;
                break;
            default:
                badge.classList.add('unknown');
                badge.innerHTML = '<i class="fas fa-question me-1"></i>' + text;
        }
    }

    showLoadingSpinner(elementId, show = true) {
        const element = document.getElementById(elementId);
        if (!element) return;

        if (show) {
            element.style.display = 'flex';
        } else {
            element.style.display = 'none';
        }
    }

    setRefreshButtonLoading(isLoading = true) {
        const refreshBtn = document.getElementById('refreshButton');
        const refreshIcon = document.getElementById('refreshIcon');
        
        if (!refreshBtn || !refreshIcon) return;

        if (isLoading) {
            refreshBtn.disabled = true;
            refreshIcon.classList.add('fa-spin-custom');
        } else {
            refreshBtn.disabled = false;
            refreshIcon.classList.remove('fa-spin-custom');
        }
    }

    setChartsRefreshButtonLoading(isLoading = true) {
        const refreshBtn = document.getElementById('refreshChartsBtn');
        const refreshIcon = document.getElementById('refreshChartsIcon');
        
        if (!refreshBtn || !refreshIcon) return;

        if (isLoading) {
            refreshBtn.disabled = true;
            refreshIcon.classList.add('fa-spin-custom');
        } else {
            refreshBtn.disabled = false;
            refreshIcon.classList.remove('fa-spin-custom');
        }
    }

    setupEventListeners() {
        // Device selector change
        const deviceSelector = document.getElementById('deviceSelector');
        if (deviceSelector) {
            deviceSelector.addEventListener('change', (e) => {
                if (e.target.value) {
                    this.selectDevice(parseInt(e.target.value));
                } else {
                    this.currentDeviceId = null;
                    document.getElementById('deviceNotSelected').style.display = 'block';
                    document.getElementById('deviceContent').style.display = 'none';
                }
            });
        }

        // Refresh button
        const refreshBtn = document.getElementById('refreshButton');
        if (refreshBtn) {
            refreshBtn.addEventListener('click', () => {
                this.refreshCurrentDevice();
            });
        }

        // Add device button
        const addDeviceBtn = document.querySelector('.add-device-button');
        if (addDeviceBtn) {
            addDeviceBtn.addEventListener('click', () => {
                this.showAddDeviceModal();
            });
        }

        // Device config form
        const configForm = document.getElementById('deviceConfigForm');
        if (configForm) {
            configForm.addEventListener('submit', (e) => {
                e.preventDefault();
                this.saveDeviceConfig();
            });
        }

        // Test connection button
        const testBtn = document.getElementById('testConnectionBtn');
        if (testBtn) {
            testBtn.addEventListener('click', () => {
                this.testConnection();
            });
        }

        // Excel export button
        const exportExcelBtn = document.getElementById('exportExcelBtn');
        if (exportExcelBtn) {
            exportExcelBtn.addEventListener('click', () => {
                this.exportToExcel();
            });
        }

        // Refresh charts button
        const refreshChartsBtn = document.getElementById('refreshChartsBtn');
        if (refreshChartsBtn) {
            refreshChartsBtn.addEventListener('click', () => {
                this.refreshCharts();
            });
        }

        // Apply filter button
        const applyFilterBtn = document.getElementById('applyFilterBtn');
        if (applyFilterBtn) {
            applyFilterBtn.addEventListener('click', () => {
                this.applyStatisticsFilter();
            });
        }
    }

    setupTabs() {
        const tabButtons = document.querySelectorAll('.custom-tab-button');
        const tabPanes = document.querySelectorAll('.tab-pane');

        tabButtons.forEach(button => {
            button.addEventListener('click', (e) => {
                const targetId = button.getAttribute('data-bs-target');
                
                // Remove active from all tabs
                tabButtons.forEach(btn => btn.classList.remove('active'));
                tabPanes.forEach(pane => pane.classList.remove('show', 'active'));
                
                // Add active to clicked tab
                button.classList.add('active');
                const targetPane = document.querySelector(targetId);
                if (targetPane) {
                    targetPane.classList.add('show', 'active');
                }
                
                // Load tab-specific content
                this.onTabChange(targetId);
            });
        });
    }

    async onTabChange(targetTab) {
        if (!this.currentDeviceId) return;

        // Check admin permission for config tab
        if (targetTab === '#config' && !this.isAdmin) {
            this.showAlert('Bạn không có quyền truy cập tab Config. Chỉ Admin mới có quyền này.', 'warning');
            return;
        }

        switch (targetTab) {
            case '#measures':
                await this.loadMeasuresData();
                break;
            case '#statistics':
                await this.loadStatisticsData();
                break;
            case '#config':
                if (this.isAdmin) {
                    await this.loadConfigData();
                }
                break;
            case '#realtime':
                this.startRealTimeUpdates();
                break;
        }

        // Stop realtime updates when not on realtime tab
        if (targetTab !== '#realtime') {
            this.stopRealTimeUpdates();
        }
    }

    async loadMeasuresData() {
        if (!this.currentDeviceId) return;
        await this.loadDeviceData(this.currentDeviceId);
    }

    async loadStatisticsData() {
        if (!this.currentDeviceId) return;
        
        try {
            // Show loading indicator
            this.showLoadingSpinner('chartsLoadingIndicator', true);
            this.showLoadingSpinner('chartsContainer', false);
            
            // Load historical readings for charts
            const endTime = new Date();
            const startTime = new Date(endTime.getTime() - 24 * 60 * 60 * 1000); // Last 24 hours
            
            const response = await fetch(`/api/devicereadings?deviceId=${this.currentDeviceId}&startTime=${startTime.toISOString()}&endTime=${endTime.toISOString()}&pageSize=50`);
            
            if (response.ok) {
                const data = await response.json();
                const readings = data.readings || [];
                console.log(`Statistics data loaded: ${readings.length} readings`);
                this.updateCharts(readings);
            } else {
                console.warn('Could not load statistics data from API, showing empty charts');
                // Initialize charts with empty data (will show 0 values)
                this.updateCharts([]);
            }
        } catch (error) {
            console.error('Error loading statistics:', error);
            console.warn('Initializing charts with empty data');
            // Initialize charts with empty data (will show 0 values)
            this.updateCharts([]);
        } finally {
            // Hide loading indicator and show charts
            this.showLoadingSpinner('chartsLoadingIndicator', false);
            this.showLoadingSpinner('chartsContainer', true);
            // Note: chartsContainer should be visible, so we set show to true
            document.getElementById('chartsContainer').style.display = 'flex';
        }
    }

    async loadConfigData() {
        if (!this.currentDeviceId) return;
        
        try {
            console.log(`Loading config data for device ${this.currentDeviceId}`);
            
            // Load device info
            const deviceResponse = await fetch(`/api/devices/${this.currentDeviceId}`);
            if (deviceResponse.ok) {
                const device = await deviceResponse.json();
                this.populateConfigForm(device);
            } else {
                // Use fallback data from devices array
                const device = this.devices.find(d => d.id == this.currentDeviceId);
                if (device) {
                    this.populateConfigForm(device);
                }
            }
            
            // Load connection status using DeviceConnection API
            await this.loadConnectionStatus();
            
            // Setup config form event listeners
            this.setupConfigEventListeners();
            
        } catch (error) {
            console.error('Error loading config:', error);
            this.showAlert('Lỗi khi tải cấu hình thiết bị', 'danger');
        }
    }

    populateConfigForm(device) {
        const deviceName = document.getElementById('deviceName');
        const deviceIp = document.getElementById('deviceIp');
        const devicePort = document.getElementById('devicePort');
        const deviceSlaveId = document.getElementById('deviceSlaveId');
        const deviceTimeout = document.getElementById('deviceTimeout');
        const deviceDescription = document.getElementById('deviceDescription');
        
        if (deviceName) deviceName.value = device.name || '';
        if (deviceIp) deviceIp.value = device.ipAddress || '';
        if (devicePort) devicePort.value = device.port || 502;
        if (deviceSlaveId) deviceSlaveId.value = device.slaveId || 255;
        if (deviceTimeout) deviceTimeout.value = device.timeout || 5000;
        if (deviceDescription) deviceDescription.value = device.description || '';
        
        console.log('Config form populated with device data:', device);
    }

    async loadConnectionStatus() {
        if (!this.currentDeviceId) return;
        
        try {
            console.log(`Loading connection status for device ${this.currentDeviceId}`);
            
            const response = await fetch(`/api/DeviceConnection/status/${this.currentDeviceId}`);
            
            if (response.ok) {
                const connectionStatus = await response.json();
                console.log('Connection status:', connectionStatus);
                this.updateConnectionDetails(connectionStatus);
            } else {
                console.warn('Could not load connection status from API');
                this.updateConnectionDetails({
                    isConnected: false,
                    errorMessage: 'Không thể kiểm tra trạng thái kết nối',
                    lastUpdated: null
                });
            }
        } catch (error) {
            console.error('Error loading connection status:', error);
            this.updateConnectionDetails({
                isConnected: false,
                errorMessage: 'Lỗi khi kiểm tra kết nối',
                lastUpdated: null
            });
        }
    }

    updateConnectionDetails(connectionStatus) {
        const statusIndicator = document.querySelector('#connectionDetails .status-indicator .badge');
        const responseTime = document.getElementById('responseTime');
        const lastConnection = document.getElementById('lastConnection');
        
        if (statusIndicator) {
            if (connectionStatus.isConnected) {
                statusIndicator.className = 'badge bg-success';
                statusIndicator.innerHTML = '<i class="fas fa-check me-1"></i>Đã kết nối';
            } else {
                statusIndicator.className = 'badge bg-danger';
                statusIndicator.innerHTML = '<i class="fas fa-times me-1"></i>Ngắt kết nối';
            }
        }
        
        if (responseTime) {
            responseTime.textContent = connectionStatus.isConnected ? '< 100ms' : '--';
        }
        
        if (lastConnection) {
            if (connectionStatus.lastUpdated) {
                const lastUpdate = new Date(connectionStatus.lastUpdated);
                lastConnection.textContent = lastUpdate.toLocaleString('vi-VN');
            } else {
                lastConnection.textContent = '--';
            }
        }
        
        // Show error message if any
        if (connectionStatus.errorMessage) {
            console.warn('Connection error:', connectionStatus.errorMessage);
        }
    }

    setupConfigEventListeners() {
        // Remove existing listeners to prevent duplicates
        const configForm = document.getElementById('deviceConfigForm');
        const testConnectionBtn = document.getElementById('testConnectionBtn');
        const deleteDeviceBtn = document.getElementById('deleteDeviceBtn');
        
        // Config form submit
        if (configForm) {
            configForm.removeEventListener('submit', this.handleConfigSubmit);
            this.handleConfigSubmit = async (e) => {
                e.preventDefault();
                await this.saveDeviceConfig();
            };
            configForm.addEventListener('submit', this.handleConfigSubmit);
        }
        
        // Test connection button
        if (testConnectionBtn) {
            testConnectionBtn.removeEventListener('click', this.handleTestConnection);
            this.handleTestConnection = async () => {
                await this.testDeviceConnection();
            };
            testConnectionBtn.addEventListener('click', this.handleTestConnection);
        }
        
        // Delete device button
        if (deleteDeviceBtn) {
            deleteDeviceBtn.removeEventListener('click', this.handleDeleteDevice);
            this.handleDeleteDevice = async () => {
                await this.deleteDevice();
            };
            deleteDeviceBtn.addEventListener('click', this.handleDeleteDevice);
        }
    }

    async testDeviceConnection() {
        if (!this.currentDeviceId) return;
        
        const testBtn = document.getElementById('testConnectionBtn');
        if (!testBtn) return;
        
        try {
            // Update button state
            testBtn.disabled = true;
            testBtn.innerHTML = '<i class="fas fa-spinner fa-spin me-1"></i>Đang test...';
            
            console.log(`Testing connection for device ${this.currentDeviceId}`);
            
            const response = await fetch(`/api/DeviceConnection/test/${this.currentDeviceId}`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                }
            });
            
            if (response.ok) {
                const testResult = await response.json();
                console.log('Connection test result:', testResult);
                
                // Update connection details with test result
                this.updateConnectionDetails({
                    isConnected: testResult.isConnected,
                    errorMessage: testResult.errorMessage,
                    lastUpdated: testResult.testTime
                });
                
                // Show notification
                if (testResult.isConnected) {
                    this.showAlert('Kết nối thành công!', 'success');
                } else {
                    this.showAlert(`Kết nối thất bại: ${testResult.errorMessage || 'Không thể kết nối'}`, 'danger');
                }
            } else {
                throw new Error('API test connection failed');
            }
            
        } catch (error) {
            console.error('Error testing connection:', error);
            this.showAlert('Lỗi khi test kết nối', 'danger');
            
            // Update status to show error
            this.updateConnectionDetails({
                isConnected: false,
                errorMessage: 'Lỗi khi test kết nối',
                lastUpdated: new Date()
            });
        } finally {
            // Restore button state
            testBtn.disabled = false;
            testBtn.textContent = 'Test kết nối';
        }
    }

    async saveDeviceConfig() {
        if (!this.currentDeviceId) return;
        
        try {
            const deviceName = document.getElementById('deviceName')?.value;
            const deviceIp = document.getElementById('deviceIp')?.value;
            const devicePort = document.getElementById('devicePort')?.value;
            const deviceSlaveId = document.getElementById('deviceSlaveId')?.value;
            const deviceTimeout = document.getElementById('deviceTimeout')?.value;
            const deviceDescription = document.getElementById('deviceDescription')?.value;
            
            // Validate input
            if (!deviceName || !deviceIp) {
                this.showAlert('Vui lòng nhập đầy đủ tên thiết bị và địa chỉ IP', 'warning');
                return;
            }
            
            // Validate IP address format
            const ipRegex = /^(?:(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\.){3}(?:25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)$/;
            if (!ipRegex.test(deviceIp)) {
                this.showAlert('Địa chỉ IP không hợp lệ', 'warning');
                return;
            }
            
            // Validate port range
            const port = parseInt(devicePort) || 502;
            if (port < 1 || port > 65535) {
                this.showAlert('Port phải từ 1-65535', 'warning');
                return;
            }
            
            // Validate slave ID range
            const slaveId = parseInt(deviceSlaveId) || 255;
            if (slaveId < 0 || slaveId > 255) {
                this.showAlert('Slave ID phải từ 0-255', 'warning');
                return;
            }
            
            // Validate timeout
            const timeout = parseInt(deviceTimeout) || 5000;
            if (timeout < 1000 || timeout > 30000) {
                this.showAlert('Timeout phải từ 1000-30000ms', 'warning');
                return;
            }
            
            // Validate current device ID
            if (!this.currentDeviceId) {
                this.showAlert('Vui lòng chọn thiết bị trước khi lưu cấu hình', 'warning');
                return;
            }
            
            const configData = {
                ipAddress: deviceIp,
                port: port,
                slaveId: slaveId,
                timeout: timeout,
                protocol: 0 // ProtocolType.ModbusTcp = 0 (matches C# enum)
            };
            
            console.log('Saving device config:', configData);
            console.log('Current device ID:', this.currentDeviceId);
            console.log('Request URL:', `/api/DeviceConnection/config/${this.currentDeviceId}`);
            
            // Show saving state
            const saveBtn = document.querySelector('#deviceConfigForm button[type="submit"]');
            const originalBtnText = saveBtn ? saveBtn.innerHTML : '';
            if (saveBtn) {
                saveBtn.disabled = true;
                saveBtn.innerHTML = '<i class="fas fa-spinner fa-spin me-1"></i>Đang lưu...';
            }
            
            const response = await fetch(`/api/DeviceConnection/config/${this.currentDeviceId}`, {
                method: 'PUT',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify(configData)
            });
            
            console.log('Response status:', response.status, response.statusText);
            console.log('Response headers:', Object.fromEntries(response.headers.entries()));
            
            if (response.ok) {
                const result = await response.json();
                console.log('Config saved successfully:', result);
                this.showAlert('Cấu hình đã được lưu thành công!', 'success');
                
                // Update local devices array
                const device = this.devices.find(d => d.id == this.currentDeviceId);
                if (device) {
                    device.ipAddress = deviceIp;
                    device.port = parseInt(devicePort);
                    device.slaveId = parseInt(deviceSlaveId);
                    device.timeout = parseInt(deviceTimeout);
                    device.lastUpdated = new Date();
                }
                
                // Reload connection status after saving
                setTimeout(() => {
                    this.loadConnectionStatus();
                }, 1000);
                
            } else {
                // Improved error handling
                let errorMessage = `HTTP ${response.status}: ${response.statusText}`;
                
                try {
                    const errorData = await response.json();
                    console.error('API Error Response:', errorData);
                    
                    if (errorData.message) {
                        errorMessage = errorData.message;
                    } else if (errorData.error) {
                        errorMessage = errorData.error;
                    } else if (errorData.title) {
                        errorMessage = errorData.title;
                    }
                } catch (parseError) {
                    console.error('Could not parse error response:', parseError);
                    // Try to get text response
                    try {
                        const errorText = await response.text();
                        console.error('Error response text:', errorText);
                        if (errorText) {
                            errorMessage = errorText;
                        }
                    } catch (textError) {
                        console.error('Could not get error text:', textError);
                    }
                }
                
                throw new Error(errorMessage);
            }
            
        } catch (error) {
            console.error('Error saving device config:', error);
            this.showAlert(`Lỗi khi lưu cấu hình: ${error.message}`, 'danger');
        } finally {
            // Restore button state
            const saveBtn = document.querySelector('#deviceConfigForm button[type="submit"]');
            if (saveBtn && originalBtnText) {
                saveBtn.disabled = false;
                saveBtn.innerHTML = originalBtnText;
            }
        }
    }

    async deleteDevice() {
        if (!this.currentDeviceId) {
            this.showAlert('Vui lòng chọn thiết bị trước', 'warning');
            return;
        }

        const device = this.devices.find(d => d.id == this.currentDeviceId);
        const deviceName = device ? device.name : `Device ${this.currentDeviceId}`;

        if (!confirm(`Bạn có chắc chắn muốn xóa thiết bị "${deviceName}"?\n\nHành động này không thể hoàn tác.`)) {
            return;
        }

        try {
            console.log(`Deleting device ${this.currentDeviceId}`);

            const response = await fetch(`/api/devices/${this.currentDeviceId}`, {
                method: 'DELETE',
                headers: {
                    'Content-Type': 'application/json'
                }
            });

            if (response.ok) {
                this.showAlert(`Thiết bị "${deviceName}" đã được xóa thành công!`, 'success');
                
                // Remove device from local array
                this.devices = this.devices.filter(d => d.id != this.currentDeviceId);
                
                // Reset current device
                this.currentDeviceId = null;
                
                // Update UI
                this.populateDeviceSelector();
                
                // Hide device content and show no device selected
                document.getElementById('deviceNotSelected').style.display = 'block';
                document.getElementById('deviceContent').style.display = 'none';
                
                // Reload page after 2 seconds
                setTimeout(() => {
                    window.location.reload();
                }, 2000);
                
            } else {
                const errorData = await response.json();
                throw new Error(errorData.message || 'Failed to delete device');
            }

        } catch (error) {
            console.error('Error deleting device:', error);
            this.showAlert(`Lỗi khi xóa thiết bị: ${error.message}`, 'danger');
        }
    }

    updateCharts(readings) {
        // Ensure readings is an array and has data
        if (!readings || !Array.isArray(readings)) {
            readings = [];
        }

        // Group readings by parameter
        const parameterGroups = {};
        readings.forEach(reading => {
            if (reading && reading.parameterCode) {
                if (!parameterGroups[reading.parameterCode]) {
                    parameterGroups[reading.parameterCode] = [];
                }
                parameterGroups[reading.parameterCode].push(reading);
            }
        });

        // Update specific charts with proper fallback to empty arrays
        this.updateChart('voltageChart', parameterGroups['VOLTAGE_L1N'] || [], 'Điện áp (V)');
        this.updateChart('currentChart', parameterGroups['CURRENT_A'] || [], 'Dòng điện (A)');
        this.updateChart('powerChart', parameterGroups['ACTIVE_POWER_A'] || [], 'Công suất (kW)');
        this.updateChart('frequencyChart', parameterGroups['FREQUENCY'] || [], 'Tần số (Hz)');
    }

    updateChart(chartId, data, label) {
        const canvas = document.getElementById(chartId);
        if (!canvas) return;

        const ctx = canvas.getContext('2d');
        
        // Destroy existing chart
        if (this.charts[chartId]) {
            this.charts[chartId].destroy();
        }

        // Handle empty data case
        let chartData = [];
        if (data && data.length > 0) {
            chartData = data.map(reading => ({
                x: new Date(reading.readingTime),
                y: reading.value || 0
            }));
        } else {
            // Create sample points with 0 values when no data
            const now = new Date();
            for (let i = 23; i >= 0; i--) {
                chartData.push({
                    x: new Date(now.getTime() - i * 60 * 60 * 1000), // Last 24 hours
                    y: 0
                });
            }
        }

        this.charts[chartId] = new Chart(ctx, {
            type: 'line',
            data: {
                datasets: [{
                    label: label,
                    data: chartData,
                    borderColor: data && data.length > 0 ? 'rgb(75, 192, 192)' : 'rgb(200, 200, 200)',
                    backgroundColor: data && data.length > 0 ? 'rgba(75, 192, 192, 0.2)' : 'rgba(200, 200, 200, 0.1)',
                    tension: 0.1,
                    pointRadius: data && data.length > 0 ? 3 : 0
                }]
            },
            options: {
                responsive: true,
                plugins: {
                    title: {
                        display: true,
                        text: data && data.length > 0 ? label : `${label} - Không có dữ liệu`
                    },
                    legend: {
                        display: true
                    }
                },
                scales: {
                    x: {
                        type: 'time',
                        time: {
                            displayFormats: {
                                minute: 'HH:mm',
                                hour: 'HH:mm'
                            }
                        },
                        title: {
                            display: true,
                            text: 'Thời gian'
                        }
                    },
                    y: {
                        beginAtZero: true,
                        title: {
                            display: true,
                            text: label
                        }
                    }
                },
                elements: {
                    point: {
                        hoverRadius: 5
                    }
                }
            }
        });
    }

    async refreshCurrentDevice() {
        if (this.currentDeviceId) {
            await this.loadDeviceData(this.currentDeviceId);
            this.showAlert('Dữ liệu đã được cập nhật', 'success');
        } else {
            await this.loadDevices();
        }
    }

    startAutoRefresh() {
        if (this.refreshInterval) {
            clearInterval(this.refreshInterval);
        }
        
        this.refreshInterval = setInterval(() => {
            if (this.isAutoRefresh && this.currentDeviceId) {
                this.loadDeviceData(this.currentDeviceId);
            }
        }, 10000); // Refresh every 10 seconds
    }

    stopAutoRefresh() {
        if (this.refreshInterval) {
            clearInterval(this.refreshInterval);
            this.refreshInterval = null;
        }
    }

    // Excel Export Functions
    async exportToExcel() {
        try {
            if (!this.currentDeviceId) {
                this.showAlert('Vui lòng chọn thiết bị trước khi xuất Excel', 'warning');
                return;
            }

            // Show loading
            const exportBtn = document.getElementById('exportExcelBtn');
            const originalHtml = exportBtn.innerHTML;
            exportBtn.innerHTML = '<i class="fas fa-spinner fa-spin me-1"></i>Đang xuất...';
            exportBtn.disabled = true;

            // Get filter values
            const startDate = document.getElementById('startDate').value;
            const endDate = document.getElementById('endDate').value;
            const parameterFilter = document.getElementById('parameterFilter').value;

            // Fetch data from API
            const data = await this.fetchStatisticsData(startDate, endDate, parameterFilter);
            
            if (!data || data.length === 0) {
                this.showAlert('Không có dữ liệu để xuất', 'warning');
                return;
            }

            // Create Excel workbook
            this.createExcelFile(data);

            // Show success message
            this.showAlert('Xuất Excel thành công!', 'success');

        } catch (error) {
            console.error('Error exporting to Excel:', error);
            this.showAlert('Lỗi khi xuất Excel: ' + error.message, 'danger');
        } finally {
            // Reset button
            const exportBtn = document.getElementById('exportExcelBtn');
            exportBtn.innerHTML = '<i class="fas fa-file-excel me-1"></i>Xuất Excel';
            exportBtn.disabled = false;
        }
    }

    async fetchStatisticsData(startDate, endDate, parameterFilter) {
        try {
            let url = `/api/devicereadings?deviceId=${this.currentDeviceId}&pageSize=100`;
            
            if (startDate) {
                url += `&startTime=${new Date(startDate).toISOString()}`;
            }
            if (endDate) {
                url += `&endTime=${new Date(endDate).toISOString()}`;
            }
            if (parameterFilter) {
                // Get parameter ID from parameter filter
                const parametersResponse = await fetch('/api/DeviceParameters/active');
                if (parametersResponse.ok) {
                    const parameters = await parametersResponse.json();
                    const parameter = parameters.find(p => p.code === parameterFilter);
                    if (parameter) {
                        url += `&deviceParameterId=${parameter.id}`;
                    }
                }
            }

            const response = await fetch(url);
            if (response.ok) {
                const result = await response.json();
                return result.readings || [];
            } else {
                // Fallback to sample data
                console.warn('API không khả dụng, sử dụng dữ liệu mẫu cho statistics');
                return this.createSampleStatisticsData(startDate, endDate, parameterFilter);
            }

        } catch (error) {
            console.error('Error fetching statistics data:', error);
            console.warn('Sử dụng dữ liệu mẫu cho statistics');
            return this.createSampleStatisticsData(startDate, endDate, parameterFilter);
        }
    }

    createSampleStatisticsData(startDate, endDate, parameterFilter) {
        const data = [];
        const start = startDate ? new Date(startDate) : new Date(Date.now() - 24 * 60 * 60 * 1000); // 24h ago
        const end = endDate ? new Date(endDate) : new Date();
        
        // Create data points every 15 minutes
        const interval = 15 * 60 * 1000; // 15 minutes in milliseconds
        const dataPoints = Math.floor((end - start) / interval);
        
        const parameters = [
            { id: 1, name: "Điện áp L1-N", code: "VOLTAGE_L1N", unit: "V", baseValue: 230, variance: 10 },
            { id: 2, name: "Điện áp L2-N", code: "VOLTAGE_L2N", unit: "V", baseValue: 231, variance: 10 },
            { id: 3, name: "Điện áp L3-N", code: "VOLTAGE_L3N", unit: "V", baseValue: 229, variance: 10 },
            { id: 4, name: "Dòng điện pha A", code: "CURRENT_A", unit: "A", baseValue: 12.5, variance: 5 },
            { id: 5, name: "Dòng điện pha B", code: "CURRENT_B", unit: "A", baseValue: 11.8, variance: 5 },
            { id: 6, name: "Dòng điện pha C", code: "CURRENT_C", unit: "A", baseValue: 12.1, variance: 5 },
            { id: 7, name: "Công suất tác dụng A", code: "ACTIVE_POWER_A", unit: "kW", baseValue: 2.8, variance: 1 },
            { id: 8, name: "Công suất tác dụng B", code: "ACTIVE_POWER_B", unit: "kW", baseValue: 2.7, variance: 1 },
            { id: 9, name: "Công suất tác dụng C", code: "ACTIVE_POWER_C", unit: "kW", baseValue: 2.9, variance: 1 },
            { id: 10, name: "Tổng công suất tác dụng", code: "TOTAL_ACTIVE_POWER", unit: "kW", baseValue: 8.4, variance: 2 },
            { id: 11, name: "Tần số", code: "FREQUENCY", unit: "Hz", baseValue: 50.0, variance: 0.2 }
        ];

        // Filter parameters if specified
        let targetParameters = parameters;
        if (parameterFilter) {
            targetParameters = parameters.filter(p => p.code === parameterFilter);
        }

        for (let i = 0; i < dataPoints; i++) {
            const timestamp = new Date(start.getTime() + (i * interval));
            
            targetParameters.forEach(param => {
                const reading = {
                    id: data.length + 1,
                    deviceId: this.currentDeviceId,
                    deviceParameterId: param.id,
                    parameterName: param.name,
                    parameterCode: param.code,
                    value: param.baseValue + (Math.random() - 0.5) * param.variance,
                    unit: param.unit,
                    decimalPlaces: 2,
                    isValid: Math.random() > 0.05, // 95% valid readings
                    readingTime: timestamp,
                    readingStatus: "Success"
                };
                
                if (!reading.isValid) {
                    reading.errorMessage = "Lỗi đọc tín hiệu";
                }
                
                data.push(reading);
            });
        }

        return data.sort((a, b) => new Date(b.readingTime) - new Date(a.readingTime));
    }

    createExcelFile(data) {
        try {
            // Prepare data for Excel
            const excelData = data.map(reading => ({
                'Thời gian': new Date(reading.readingTime).toLocaleString('vi-VN'),
                'Tham số': reading.parameterName,
                'Mã tham số': reading.parameterCode,
                'Giá trị': reading.value,
                'Đơn vị': reading.unit,
                'Trạng thái': reading.isValid ? 'Hợp lệ' : 'Không hợp lệ',
                'Ghi chú': reading.errorMessage || ''
            }));

            // Create workbook
            const ws = XLSX.utils.json_to_sheet(excelData);
            const wb = XLSX.utils.book_new();
            
            // Set column widths
            const colWidths = [
                { wch: 20 }, // Thời gian
                { wch: 25 }, // Tham số
                { wch: 15 }, // Mã tham số
                { wch: 12 }, // Giá trị
                { wch: 10 }, // Đơn vị
                { wch: 12 }, // Trạng thái
                { wch: 30 }  // Ghi chú
            ];
            ws['!cols'] = colWidths;

            // Add worksheet to workbook
            const deviceName = this.getCurrentDeviceName();
            const sheetName = `${deviceName}_Statistics`.substring(0, 31); // Excel sheet name limit
            XLSX.utils.book_append_sheet(wb, ws, sheetName);

            // Generate filename with timestamp
            const now = new Date();
            const timestamp = now.toISOString().slice(0, 19).replace(/[T:]/g, '_');
            const filename = `PM5320_${deviceName}_Statistics_${timestamp}.xlsx`;

            // Save file
            XLSX.writeFile(wb, filename);

        } catch (error) {
            console.error('Error creating Excel file:', error);
            throw new Error('Không thể tạo file Excel');
        }
    }

    getCurrentDeviceName() {
        const device = this.devices.find(d => d.id === this.currentDeviceId);
        return device ? device.name.replace(/[^a-zA-Z0-9]/g, '_') : 'Unknown';
    }

    async refreshCharts() {
        if (!this.currentDeviceId) return;
        
        try {
            const refreshBtn = document.getElementById('refreshChartsBtn');
            const originalHtml = refreshBtn.innerHTML;
            refreshBtn.innerHTML = '<i class="fas fa-spinner fa-spin me-1"></i>Đang tải...';
            refreshBtn.disabled = true;

            await this.loadStatisticsData();
            this.showAlert('Biểu đồ đã được cập nhật', 'success');

        } catch (error) {
            console.error('Error refreshing charts:', error);
            this.showAlert('Lỗi khi làm mới biểu đồ', 'danger');
        } finally {
            const refreshBtn = document.getElementById('refreshChartsBtn');
            refreshBtn.innerHTML = '<i class="fas fa-sync-alt me-1"></i>Làm mới';
            refreshBtn.disabled = false;
        }
    }

    // Statistics Filter and Management Methods
    initializeDateFilters() {
        const endDate = new Date();
        const startDate = new Date(endDate.getTime() - 24 * 60 * 60 * 1000); // Last 24 hours
        
        document.getElementById('startDate').value = this.formatDateTimeLocal(startDate);
        document.getElementById('endDate').value = this.formatDateTimeLocal(endDate);
    }

    formatDateTimeLocal(date) {
        const year = date.getFullYear();
        const month = String(date.getMonth() + 1).padStart(2, '0');
        const day = String(date.getDate()).padStart(2, '0');
        const hours = String(date.getHours()).padStart(2, '0');
        const minutes = String(date.getMinutes()).padStart(2, '0');
        
        return `${year}-${month}-${day}T${hours}:${minutes}`;
    }

    async applyStatisticsFilter() {
        if (!this.currentDeviceId) {
            this.showAlert('Vui lòng chọn thiết bị trước', 'warning');
            return;
        }

        try {
            const applyBtn = document.getElementById('applyFilterBtn');
            const chartsContainer = document.getElementById('chartsContainer');
            const loadingIndicator = document.getElementById('chartsLoadingIndicator');
            
            // Show loading state
            applyBtn.innerHTML = '<i class="fas fa-spinner fa-spin me-1"></i>Đang lọc...';
            applyBtn.disabled = true;
            
            if (chartsContainer) chartsContainer.style.display = 'none';
            if (loadingIndicator) loadingIndicator.style.display = 'block';

            // Get filter values
            const startDate = document.getElementById('startDate').value;
            const endDate = document.getElementById('endDate').value;
            const parameterFilter = document.getElementById('parameterFilter').value;

            // Validate dates
            if (startDate && endDate && new Date(startDate) > new Date(endDate)) {
                this.showAlert('Ngày bắt đầu phải nhỏ hơn ngày kết thúc', 'warning');
                return;
            }

            // Fetch filtered data
            const data = await this.fetchStatisticsData(startDate, endDate, parameterFilter);
            
            // Update charts
            this.updateCharts(data);
            
            // Update statistics table
            this.updateStatisticsTable(data);

            this.showAlert('Đã áp dụng bộ lọc thành công', 'success');

        } catch (error) {
            console.error('Error applying filter:', error);
            this.showAlert('Lỗi khi áp dụng bộ lọc: ' + error.message, 'danger');
        } finally {
            const applyBtn = document.getElementById('applyFilterBtn');
            const chartsContainer = document.getElementById('chartsContainer');
            const loadingIndicator = document.getElementById('chartsLoadingIndicator');
            
            // Hide loading state
            if (applyBtn) {
                applyBtn.innerHTML = '<i class="fas fa-filter me-1"></i>Áp dụng';
                applyBtn.disabled = false;
            }
            
            if (chartsContainer) chartsContainer.style.display = 'flex';
            if (loadingIndicator) loadingIndicator.style.display = 'none';
        }
    }

    updateStatisticsTable(data) {
        const tableBody = document.getElementById('statisticsTableBody');
        if (!tableBody) return;

        if (!data || data.length === 0) {
            tableBody.innerHTML = `
                <tr>
                    <td colspan="5" class="text-center text-muted">
                        <i class="fas fa-info-circle me-2"></i>
                        Không có dữ liệu
                    </td>
                </tr>
            `;
            return;
        }

        const rows = data.slice(0, 100).map(reading => { // Limit to 100 rows for performance
            const statusClass = reading.isValid ? 'text-success' : 'text-danger';
            const statusText = reading.isValid ? 'Hợp lệ' : 'Không hợp lệ';
            
            return `
                <tr>
                    <td>${new Date(reading.readingTime).toLocaleString('vi-VN')}</td>
                    <td>${reading.parameterName}</td>
                    <td class="text-end">${reading.value.toFixed(reading.decimalPlaces || 2)}</td>
                    <td>${reading.unit}</td>
                    <td><span class="${statusClass}">${statusText}</span></td>
                </tr>
            `;
        }).join('');

        tableBody.innerHTML = rows;

        // Show message if data was truncated
        if (data.length > 100) {
            const extraRows = data.length - 100;
            tableBody.innerHTML += `
                <tr class="table-warning">
                    <td colspan="5" class="text-center">
                        <i class="fas fa-info-circle me-2"></i>
                        Hiển thị 100 dòng đầu tiên. Còn ${extraRows} dòng nữa.
                        <button class="btn btn-sm btn-outline-primary ms-2" onclick="deviceManager.exportToExcel()">
                            Xuất Excel để xem tất cả
                        </button>
                    </td>
                </tr>
            `;
        }
    }

    showAlert(message, type = 'info') {
        const alertDiv = document.createElement('div');
        alertDiv.className = `alert alert-${type} alert-dismissible fade show position-fixed`;
        alertDiv.style.cssText = 'top: 20px; right: 20px; z-index: 9999; min-width: 300px;';
        alertDiv.innerHTML = `
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        `;
        
        document.body.appendChild(alertDiv);
        
        setTimeout(() => {
            alertDiv.remove();
        }, 5000);
    }

    showAddDeviceModal() {
        // Redirect to main page where add device modal exists
        window.location.href = '/';
    }

    // Initialize Charts
    initializeCharts() {
        this.initializeRealtimeChart();
    }

    initializeRealtimeChart() {
        const ctx = document.getElementById('realtimeChart');
        if (!ctx) return;

        this.charts.realtime = new Chart(ctx, {
            type: 'line',
            data: {
                labels: [],
                datasets: [
                    {
                        label: 'Điện áp pha A (V)',
                        data: [],
                        borderColor: 'rgb(255, 99, 132)',
                        backgroundColor: 'rgba(255, 99, 132, 0.1)',
                        tension: 0.1
                    },
                    {
                        label: 'Điện áp pha B (V)',
                        data: [],
                        borderColor: 'rgb(54, 162, 235)',
                        backgroundColor: 'rgba(54, 162, 235, 0.1)',
                        tension: 0.1
                    },
                    {
                        label: 'Điện áp pha C (V)',
                        data: [],
                        borderColor: 'rgb(255, 205, 86)',
                        backgroundColor: 'rgba(255, 205, 86, 0.1)',
                        tension: 0.1
                    }
                ]
            },
            options: {
                responsive: true,
                scales: {
                    x: {
                        type: 'time',
                        time: {
                            displayFormats: {
                                second: 'HH:mm:ss'
                            }
                        },
                        title: {
                            display: true,
                            text: 'Thời gian'
                        }
                    },
                    y: {
                        title: {
                            display: true,
                            text: 'Điện áp (V)'
                        }
                    }
                },
                plugins: {
                    title: {
                        display: true,
                        text: 'Biểu đồ thời gian thực'
                    }
                }
            }
        });
    }

    // Realtime data loading
    async loadRealTimeData() {
        if (!this.currentDeviceId) return;

        try {
            console.log(`Loading real-time data for device ID: ${this.currentDeviceId}`);
            
            // Use the new API endpoint that provides comprehensive device data
            const response = await fetch(`/api/DeviceReadings/device/${this.currentDeviceId}/all`);
            
            if (response.ok) {
                const deviceData = await response.json();
                console.log('Real-time device data:', deviceData);
                
                // Update real-time display with latest readings
                this.updateRealTimeDisplay(deviceData);
                this.updateRealTimeChart(deviceData);
                
                // Update connection status
                this.updateConnectionStatus(deviceData.isConnected, deviceData.errorMessage);
                
            } else {
                console.warn('Failed to load realtime data from API, using sample data');
                this.loadSampleRealTimeData();
            }
        } catch (error) {
            console.error('Error loading realtime data:', error);
            this.loadSampleRealTimeData();
        }
    }

    loadSampleRealTimeData() {
        const sampleData = {
            deviceId: this.currentDeviceId,
            timestamp: new Date().toISOString(),
            voltageA: 220 + (Math.random() - 0.5) * 10,
            voltageB: 220 + (Math.random() - 0.5) * 10,
            voltageC: 220 + (Math.random() - 0.5) * 10,
            currentA: 15 + (Math.random() - 0.5) * 5,
            currentB: 15 + (Math.random() - 0.5) * 5,
            currentC: 15 + (Math.random() - 0.5) * 5,
            activePower: 10 + (Math.random() - 0.5) * 2,
            reactivePower: 2 + (Math.random() - 0.5) * 1,
            powerFactor: 0.95 + (Math.random() - 0.5) * 0.1,
            frequency: 50 + (Math.random() - 0.5) * 0.2
        };

        this.updateRealTimeDisplay(sampleData);
        this.updateRealTimeChart(sampleData);
    }

    updateRealTimeDisplay(data) {
        const realtimeTab = document.getElementById('realtime');
        if (!realtimeTab) return;

        const updateValue = (id, value, unit = '', decimals = 2) => {
            const element = document.getElementById(id);
            if (element) {
                element.textContent = `${Number(value).toFixed(decimals)} ${unit}`;
            }
        };

        updateValue('rt-voltage-a', data.voltageA, 'V');
        updateValue('rt-voltage-b', data.voltageB, 'V');
        updateValue('rt-voltage-c', data.voltageC, 'V');
        updateValue('rt-current-a', data.currentA, 'A');
        updateValue('rt-current-b', data.currentB, 'A');
        updateValue('rt-current-c', data.currentC, 'A');
        updateValue('rt-active-power', data.activePower, 'kW');
        updateValue('rt-reactive-power', data.reactivePower, 'kVar');
        updateValue('rt-power-factor', data.powerFactor, '', 3);
        updateValue('rt-frequency', data.frequency, 'Hz', 1);

        // Update timestamp
        const timestampElement = document.getElementById('rt-timestamp');
        if (timestampElement) {
            timestampElement.textContent = new Date(data.timestamp).toLocaleString('vi-VN');
        }

        // Update connection status
        const statusBadge = document.querySelector('.realtime-status-badge');
        if (statusBadge) {
            if (data.isConnected !== false) {
                statusBadge.className = 'badge bg-success realtime-status-badge';
                statusBadge.innerHTML = '<i class="fas fa-circle me-1"></i>Online';
            } else {
                statusBadge.className = 'badge bg-danger realtime-status-badge';
                statusBadge.innerHTML = '<i class="fas fa-circle me-1"></i>Offline';
            }
        }

        // Show error message if any
        if (data.errorMessage) {
            this.showNotification(`Lỗi kết nối: ${data.errorMessage}`, 'warning');
        }
    }

    updateRealTimeChart(data) {
        if (!this.charts.realtime) return;

        const chart = this.charts.realtime;
        const now = new Date(data.timestamp);

        // Add new data point
        chart.data.labels.push(now);
        chart.data.datasets[0].data.push(data.voltageA);
        chart.data.datasets[1].data.push(data.voltageB);
        chart.data.datasets[2].data.push(data.voltageC);

        // Keep only last 30 points
        if (chart.data.labels.length > 30) {
            chart.data.labels.shift();
            chart.data.datasets.forEach(dataset => {
                dataset.data.shift();
            });
        }

        chart.update('none');
    }

    // Test Modbus connection using DeviceConnectionController
    async testModbusConnection() {
        if (!this.currentDeviceId) {
            this.showNotification('Vui lòng chọn thiết bị trước', 'warning');
            return;
        }

        const button = document.querySelector('.test-connection-btn');
        if (button) {
            button.disabled = true;
            button.textContent = 'Đang kiểm tra...';
        }

        try {
            console.log(`Testing connection for device ID: ${this.currentDeviceId}`);
            
            // Use the new DeviceConnectionController API
            const response = await fetch(`/api/DeviceConnection/test/${this.currentDeviceId}`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                }
            });

            if (response.ok) {
                const result = await response.json();
                console.log('Connection test result:', result);
                
                if (result.isConnected) {
                    this.showNotification(
                        `Kết nối thành công với ${result.deviceName} (${result.ipAddress}:${result.port})`, 
                        'success'
                    );
                    this.updateConnectionStatus(true);
                } else {
                    this.showNotification(
                        `Không thể kết nối với ${result.deviceName}: ${result.errorMessage || 'Lỗi không xác định'}`, 
                        'error'
                    );
                    this.updateConnectionStatus(false, result.errorMessage);
                }
           
            } else {
                const errorData = await response.json();
                this.showNotification(
                    `Lỗi kiểm tra kết nối: ${errorData.error || response.statusText}`, 
                    'error'
                );
                this.updateConnectionStatus(false, errorData.error);
            }

        } catch (error) {
            console.error('Error testing connection:', error);
            this.showNotification('Lỗi hệ thống khi kiểm tra kết nối', 'error');
            this.updateConnectionStatus(false, error.message);
        } finally {
            if (button) {
                button.disabled = false;
                button.textContent = 'Kiểm tra kết nối';
            }
        }
    }

    startRealTimeUpdates() {
        this.stopRealTimeUpdates();
        
        // Load initial data
        this.loadRealTimeData();
        
        // Set up interval for updates every 2 seconds
        this.realtimeInterval = setInterval(() => {
            this.loadRealTimeData();
        }, 2000);
    }

    stopRealTimeUpdates() {
        if (this.realtimeInterval) {
            clearInterval(this.realtimeInterval);
            this.realtimeInterval = null;
        }
    }

    showNotification(message, type = 'info') {
        // Create notification element
        const notification = document.createElement('div');
        notification.className = `alert alert-${type === 'error' ? 'danger' : type} alert-dismissible fade show position-fixed`;
        notification.style.cssText = 'top: 20px; right: 20px; z-index: 9999; min-width: 300px;';
        notification.innerHTML = `
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close"></button>
        `;

        // Add to body
        document.body.appendChild(notification);

        // Auto remove after 5 seconds
        setTimeout(() => {
            if (notification.parentNode) {
                notification.parentNode.removeChild(notification);
            }
        }, 5000);
    }

    destroy() {
        this.stopAutoRefresh();
        this.stopRealTimeUpdates();
        
        // Destroy charts
        Object.values(this.charts).forEach(chart => {
            if (chart) {
                chart.destroy();
            }
        });
    }

    showLoadingState(show = true) {
        const measurementsGrid = document.getElementById('measurementsGrid');
        const deviceContent = document.getElementById('deviceContent');
        const deviceNotSelected = document.getElementById('deviceNotSelected');

        if (show) {
            // Show loading state for measurements grid
            if (measurementsGrid) {
                measurementsGrid.innerHTML = `
                    <div class="col-12 text-center py-5">
                        <div class="spinner-border text-primary mb-3" role="status">
                            <span class="visually-hidden">Đang tải...</span>
                        </div>
                        <p class="text-muted mb-0">Đang tải dữ liệu thiết bị...</p>
                    </div>
                `;
            }

            // Show device content with loading
            if (deviceContent) {
                deviceContent.style.display = 'block';
            }
            if (deviceNotSelected) {
                deviceNotSelected.style.display = 'none';
            }
        }
    }

    showMeasuresLoading(show = true) {
        const loadingIndicator = document.getElementById('measuresLoadingIndicator');
        const measuresContainer = document.getElementById('measuresContainer');
        
        if (show) {
            if (loadingIndicator) loadingIndicator.style.display = 'block';
            if (measuresContainer) measuresContainer.style.display = 'none';
        } else {
            if (loadingIndicator) loadingIndicator.style.display = 'none';
            if (measuresContainer) measuresContainer.style.display = 'block';
        }
    }
}

// Initialize the device manager when DOM is ready
document.addEventListener('DOMContentLoaded', function() {
    console.log('DOM loaded, initializing PM5320 Device Manager...');
    try {
        window.deviceManager = new PM5320DeviceManager();
        console.log('PM5320 Device Manager initialized successfully');
    } catch (error) {
        console.error('Error initializing PM5320 Device Manager:', error);
    }
});

// Make sure the class is available globally
window.PM5320DeviceManager = PM5320DeviceManager;
