(() => {
 'use strict';
 document.querySelectorAll('[data-plan-catalog]').forEach(catalog => {
  const tools=catalog.querySelector('[data-catalog-tools]'),cards=Array.from(catalog.querySelectorAll('[data-plan-card]'));
  const normalize=s=>s.normalize('NFD').replace(/\p{M}/gu,'').replace(/đ/gi,'d').toLocaleLowerCase('vi');
  const search=tools.querySelector('[data-catalog-search]'),module=tools.querySelector('[data-catalog-module]'),round=tools.querySelector('[data-catalog-round]'),status=tools.querySelector('[data-catalog-status]');let page=1;
  const rounds=new Map();cards.forEach(c=>rounds.set(c.dataset.module+':'+c.dataset.round,c.dataset.roundName));
  const populate=()=>{round.replaceChildren(new Option('Tất cả đợt',''));rounds.forEach((name,id)=>{if(!module.value||id.startsWith(module.value+':'))round.add(new Option(name,id));});};populate();
  const empty=document.createElement('p');empty.className='workflow-card';empty.textContent='Không có phương án phù hợp. Thử thay đổi bộ lọc.';catalog.append(empty);
  const render=()=>{const q=normalize(search.value.trim()),found=cards.filter(c=>(!q||normalize(c.textContent+' '+c.dataset.id).includes(q))&&(!module.value||c.dataset.module===module.value)&&(!round.value||c.dataset.module+':'+c.dataset.round===round.value)&&(!status.value||(status.value==='Pending'?c.dataset.pending==='true':c.dataset.status===status.value)));const pages=Math.max(1,Math.ceil(found.length/10));page=Math.min(page,pages);cards.forEach(c=>c.hidden=true);found.slice((page-1)*10,page*10).forEach(c=>c.hidden=false);tools.querySelector('[data-catalog-count]').textContent=`Tổng ${cards.length} phương án · ${found.length} kết quả đang lọc`;tools.querySelector('[data-catalog-page]').textContent=`Trang ${page}/${pages}`;tools.querySelector('[data-catalog-prev]').disabled=page<=1;tools.querySelector('[data-catalog-next]').disabled=page>=pages;empty.hidden=found.length>0;};
  tools.querySelectorAll('input,select').forEach(control=>control.addEventListener(control===search?'input':'change',()=>{if(control===module)populate();page=1;render();}));
  tools.querySelector('[data-catalog-reset]').addEventListener('click',()=>{search.value='';module.value='';status.value='';populate();page=1;render();});tools.querySelector('[data-catalog-prev]').addEventListener('click',()=>{page--;render();});tools.querySelector('[data-catalog-next]').addEventListener('click',()=>{page++;render();});tools.hidden=false;render();
 });
})();
