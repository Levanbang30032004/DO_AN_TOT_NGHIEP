(() => {
    const credits=[...document.querySelectorAll('[data-training-credit]')], total=document.querySelector('[data-training-total]');
    function update() {
        const values=credits.map(e=>e.value.trim()).map(v=>v===''?NaN:Number(v.replace(',','.')));
        if(total)total.textContent=values.length===2&&values.every(v=>Number.isFinite(v)&&v>0)?new Intl.NumberFormat('vi-VN',{maximumFractionDigits:2}).format(values[0]+values[1]):'Chưa xác định';
    }
    credits.forEach(e=>e.addEventListener('input',update)); update();
})();
