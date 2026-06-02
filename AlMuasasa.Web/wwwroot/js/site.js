$(document).ready(function () {
    $("#searchInp").on("input", function () {
        let term = $(this).val();

        $.ajax({
            url: "/Employee/Search",
            type: "GET",
            data: { term: term },
            success: function (result) {
                $("#results").html(result);
            },
            error: function () {
                alert("Something went wrong while searching.");
            }
        });
    });
});
