var dataTable;

$(document).ready(function () {
    loadDataTable();
});

function applyFilter() {
    var from = $('#fromDate').val();
    var to = $('#toDate').val();

    if (from && to && from > to) {
        alert("'From Date' cannot be later than 'To Date'.");
        return;
    }

    dataTable.ajax.reload();
}

function resetFilter() {
    $('#fromDate').val('');
    $('#toDate').val('');
    dataTable.ajax.reload();
}

function loadDataTable() {

    dataTable = $('#tblOrders').DataTable({

        "ajax": {
            "url": "/Admin/Order/GetAll",
            "type": "GET",
            "dataSrc": function (json) {
                $('#totalFigures').text("₹" + Number(json.total).toLocaleString('en-IN', { minimumFractionDigits: 2 }));
                return json.data;
            },
            "data": function (d) {
                d.fromDate = $('#fromDate').val();
                d.toDate = $('#toDate').val();
            }
        },

        "columns": [
            { "data": "orderDate", "width": "15%" },
            { "data": "userName", "width": "15%" },
            { "data": "phoneNumber", "width": "15%" },
            { "data": "email", "width": "20%" },
            {
                "data": "orderTotal",
                "width": "15%",
                "render": function (data) {
                    return "₹" + data;
                }
            },
            {
                "data": "id",
                "width": "15%",
                "render": function (data) {
                    return `
                        <div class="text-center">
                            <a href="/Admin/Order/Details/${data}" class="btn btn-primary">
                                <i class="fas fa-info-circle"></i> Details
                            </a>
                        </div>`;
                }
            }
        ],

        "order": [[0, "desc"]]
    });
}
